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

namespace KepriAPI.Services
{
    public class AnalyticsCollectionService : IHostedService, IDisposable
    {
        private readonly Client _supabase;
        private readonly ILogger<AnalyticsCollectionService> _logger;
        private readonly IServiceProvider _serviceProvider;
        private PeriodicTimer _timer = new(TimeSpan.FromMinutes(5));
        private readonly HttpClient httpClient;

        public AnalyticsCollectionService(Client supabase, ILogger<AnalyticsCollectionService> logger, IServiceProvider serviceProvider)
        {
            _supabase = supabase;
            _logger = logger;
            _serviceProvider = serviceProvider;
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

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Analytics Collection Service started...");

            // Set the timer to run CollectData every minute
            _ = Run(cancellationToken);

            return Task.CompletedTask;
        }
        async Task Run(CancellationToken cancellationToken)
        {
            while (await _timer.WaitForNextTickAsync(cancellationToken) && !cancellationToken.IsCancellationRequested)
            {
                CollectDataAsync(null);
            }
        }

        private async void CollectDataAsync(object state)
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
                    //TODO: cache
                    string key = $"XSRF_{plant.Id}";
                    string XSRFTOKEN = _cache.GetData<string>(key)!;
                    if (XSRFTOKEN is null)
                    {
                        XSRFTOKEN = Utils.GetInverterToken("gerAPI", "Huawei2022", httpClient);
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
                        RealtimeAnalyticsV7? analytics = JsonConvert.DeserializeObject<RealtimeAnalyticsV7>(result.Content.ReadAsStringAsync().Result);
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
                        var data = JsonConvert.DeserializeObject<RealtimeAnalyticsV6>(json)!;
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



        public class RealtimeAnalyticsV7
        {
            public List<Datum> data { get; set; }
            public int failCode { get; set; }
            public string message { get; set; }
            public bool success { get; set; }
            public class DataItemMap
            {
                public double batteryDOD { get; set; }
                public double loadPower { get; set; }
                public double batterySOC { get; set; }
                public int healthState { get; set; }
                public double monthEnergy { get; set; }
                public double totalEnergy { get; set; }
                public double meterPower { get; set; }
                public double batteryPower { get; set; }
                public double pvPower { get; set; }
                public double dayEnergy { get; set; }
            }

            public class Datum
            {
                public DataItemMap dataItemMap { get; set; }
                public string plantCode { get; set; }
            }
        }




        public class RealtimeAnalyticsV6
        {
            public List<Datum> data { get; set; }
            public int failCode { get; set; }
            public object message { get; set; }
            public Params @params { get; set; }
            public bool success { get; set; }
            public class DataItemMap
            {
                public double total_income { get; set; }
                public double total_power { get; set; }
                public double day_on_grid_energy { get; set; }
                public double day_power { get; set; }
                public double day_use_energy { get; set; }
                public double day_income { get; set; }
                public int real_health_state { get; set; }
                public double month_power { get; set; }
            }

            public class Datum
            {
                public string stationCode { get; set; }
                public DataItemMap dataItemMap { get; set; }
            }

            public class Params
            {
                public long currentTime { get; set; }
                public string stationCodes { get; set; }
            }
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
