using System;
using System.Configuration;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Kepri.API.Models;
using Kepri.API.Models.Tables;
using Kepri.API.Models.Tables.PVPlant;
using Kepri.Domain.Entities;
using Kepri.Domain.Inverters;
using Kepri.Infrastructure;
using Kepri.Infrastructure.Caching;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Supabase;

namespace Kepri.API.Services.Inverter
{
    public class AnalyticsCollectionService : IHostedService, IDisposable
    {
        private readonly Client _supabase;
        private readonly ILogger<AnalyticsCollectionService> _logger;
        private readonly IServiceProvider _serviceProvider;
        private PeriodicTimer _timer = new(TimeSpan.FromMinutes(5));
        private readonly HttpClient httpClient;
        private readonly IConfiguration _configuration;
        public AnalyticsCollectionService(
            Client supabase,
            ILogger<AnalyticsCollectionService> logger,
            IServiceProvider serviceProvider,
            IConfiguration configuration
        )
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

            var now = DateTime.Now;
            using (var scope = _serviceProvider.CreateScope())
            {
                List<PVPlant> plants;
                var _cache = scope.ServiceProvider.GetRequiredService<IRedisCacheService>();
                plants = _cache.GetData<List<PVPlant>>("pv_analytics_plants")!;

                if (plants is null)
                {
                    plants = _supabase.From<PVPlant>().Get().Result.Models;
                    _cache.SetData("pv_analytics_plants", plants);
                }

                var inverterFactory = scope.ServiceProvider.GetRequiredService<IInverterFactory>();
                foreach (var plant in plants)
                {
                    _logger.LogInformation($"Analytics collected for {plant.Id}: {plant.Name}...");
                    var inverter = inverterFactory.CreateInverter(plant);
                    RealTimeData dataToInsert = await inverter.GetRealTimeData();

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