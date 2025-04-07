using Supabase;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using KepriAPI.Models.Tables;
using System.Text;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using KepriAPI.Models;
using KepriAPI.Services.Caching;
using KepriAPI.Models.Inverter.Responses;
using System.Configuration;
using KepriAPI.Models.Tables.PVPlant;

namespace KepriAPI.Services.Inverter
{
    public class AnalyticsCollectionService : IHostedService, IDisposable
    {
        private readonly Client _supabase;
        private readonly ILogger<AnalyticsCollectionService> _logger;
        private readonly IServiceProvider _serviceProvider;
        private PeriodicTimer _timer = new(TimeSpan.FromMinutes(5));
        private readonly HttpClient httpClient;
        private readonly IConfiguration _configuration;
        public AnalyticsCollectionService(Client supabase, ILogger<AnalyticsCollectionService> logger, IServiceProvider serviceProvider, IConfiguration configuration)
        {
            _supabase = supabase;
            _logger = logger;
            _serviceProvider = serviceProvider;
            _configuration = configuration;
            httpClient = new HttpClient(new HttpClientHandler()
            {
                ServerCertificateCustomValidationCallback = (x, c, s, a) =>
                {
                    _logger.LogInformation("Ssl error skipped");
                    return true;
                }
            })
            {
                Timeout = TimeSpan.FromSeconds(10)
            };
        }
        /// <summary>
        /// Runs when the service is started
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Analytics Collection Service started...");

            // Set the timer to run CollectData every minute
            _ = Run(cancellationToken);

            return Task.CompletedTask;
        }

        /// <summary>
        /// Starts the running of the data collection service
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        async Task Run(CancellationToken cancellationToken)
        {
            while (await _timer.WaitForNextTickAsync(cancellationToken) && !cancellationToken.IsCancellationRequested)
            {
                CollectDataAsync();
            }
        }

        /// <summary>
        /// Collects and inserts the data into the realtime_data table in supabase
        /// </summary>
        /// <param name="state"></param>
        private async void CollectDataAsync()
        {
            _logger.LogInformation("Executing scheduled data collection at {time}", DateTime.Now);
            //TODO: cache
            var now = DateTime.Now;
            using (var scope = _serviceProvider.CreateScope())
            {
                List<PVPlantAnalyticsRequest> plants;
                var _cache = scope.ServiceProvider.GetRequiredService<IRedisCacheService>();
                plants = _cache.GetData<List<PVPlantAnalyticsRequest>>("pv_plants")!;

                if (plants is null)
                {
                    toAnalyticRequestType(_supabase.From<PVPlant>().Get().Result.Models, out plants);
                    _cache.SetData("pv_plants", plants);
                }


                foreach (var plant in plants)
                {
                    _logger.LogInformation($"Analytics collected for {plant.Id}: {plant.Name}...");
                    RealTimeData dataToInsert;
                    //gets the inverter api token
                    string key = $"XSRF_{plant.Id}";
                    string XSRFTOKEN = _cache.GetData<string>(key)!;
                    if (XSRFTOKEN is null)
                    {
                        XSRFTOKEN = Utils.GetInverterToken(_configuration["CianLogin:userName"]!, _configuration["CianLogin:systemCode"]!, httpClient);
                        _cache.SetData(key, XSRFTOKEN);
                    }
                    //Sets the body of the request
                    StringContent content = new StringContent($"{{\"plantCodes\":\"{plant.PlantCodes}\"}}", Encoding.UTF8, "application/json");
                    content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);
                    HttpResponseMessage result;
                    try
                    {
                        result = await httpClient.PostAsync($"https://{plant.IpAddress}:27200/rest/openapi/pvms/v1/vpp/plantRealtimeKpi", content);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "probably timed out");
                        continue;
                    }
                    if (result.IsSuccessStatusCode)
                    {
                        //gets the analytics from the result as a string
                        RealtimeAnalyticsV7Response? analytics = JsonConvert.DeserializeObject<RealtimeAnalyticsV7Response>(result.Content.ReadAsStringAsync().Result);
                        if (analytics is not null)
                        {
                            dataToInsert = new()
                            {
                                PlantId = plant.Id,
                                TimeStamp = now,
                                BatteryDOD = analytics.data[0].dataItemMap.batteryDOD,
                                BatterySOC = analytics.data[0].dataItemMap.batterySOC,
                                LoadPower = analytics.data[0].dataItemMap.loadPower,
                                MeterPower = analytics.data[0].dataItemMap.meterPower,
                                BatteryPower = analytics.data[0].dataItemMap.batteryPower,
                                PVPower = analytics.data[0].dataItemMap.pvPower,
                                //DayIncome = analytics.data[0].dataItemMap.dayIncome
                            };
                        }
                        else
                        {
                            _logger.LogError("Error deserializing the realtime analytics from V7 inverter api.");
                            continue;
                        }
                    }
                    else
                    {
                        _logger.LogError("Error getting data from V7 inverter api");
                        continue;
                    }

                    //Changes the content for the V6 api
                    content = new StringContent($"{{\"stationCodes\":\"{plant.PlantCodes}\"}}", Encoding.UTF8, "application/json");
                    content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);

                    result = await httpClient.PostAsync($"https://{plant.IpAddress}:27200/thirdData/getStationRealKpi", content);
                    if (result.IsSuccessStatusCode)
                    {
                        string json = await result.Content.ReadAsStringAsync();
                        var data = JsonConvert.DeserializeObject<RealtimeAnalyticsV6Response>(json)!;
                        if (data is not null)
                            dataToInsert.DayIncome = data.data[0].dataItemMap.day_income;
                        else
                        {
                            _logger.LogError("Error deserializing the realtime analytics from V6 inverter api");
                            continue;
                        }
                    }
                    else
                    {
                        _logger.LogError("Error getting data from V6 inverter api");
                        continue;
                    }

                    try
                    {
                        await _supabase.From<RealTimeData>().Insert(dataToInsert);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error occurred when inserting into Realtime data table in supabase.");
                    }
                }
            }
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Analytics Collection Service stopped...");
            _timer.Dispose();
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            _timer?.Dispose();
        }

        private static void toAnalyticRequestType(IEnumerable<PVPlant> plants, out List<PVPlantAnalyticsRequest> result)
        {
            result = new();
            foreach (PVPlant plant in plants)
            {
                result.Add(new PVPlantAnalyticsRequest()
                {
                    Id = plant.Id,
                    Name = plant.Name,
                    PlantCodes = plant.PlantCodes,
                    IpAddress = plant.IpAddress
                });
            }
        }
    }
}