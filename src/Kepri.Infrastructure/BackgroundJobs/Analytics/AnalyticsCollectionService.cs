using Kepri.Domain.DBModels;
using Kepri.Domain.Inverters;
using Kepri.Infrastructure.Caching;
using Kepri.Infrastructure.DB;
using Kepri.Infrastructure.Inverters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Supabase;

namespace Kepri.API.Services.Inverter
{
    public class AnalyticsCollectionService : IHostedService, IDisposable
    {
        private readonly ILogger<AnalyticsCollectionService> _logger;
        private readonly IServiceProvider _serviceProvider;
        private PeriodicTimer _timer = new(TimeSpan.FromMinutes(5));
        private readonly HttpClient httpClient;
        private readonly IConfiguration _configuration;
        private readonly KepriDBContext _dbContext;
        public AnalyticsCollectionService(
            Client supabase,
            ILogger<AnalyticsCollectionService> logger,
            IServiceProvider serviceProvider,
            IConfiguration configuration,
            KepriDBContext dbContext
        )
        {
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
            _dbContext = dbContext;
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
                (List<PvPlant> plants, List<dynamic> details) = GetData();
                

                var inverterFactory = scope.ServiceProvider.GetRequiredService<IInverterFactory>();
                foreach (var plant in plants)
                {
                    _logger.LogInformation($"Analytics collected for {plant.Id}: {plant.Name}...");
                    var inverter = inverterFactory.CreateInverter(plant, details.Where(x=>x.Id==plant.Id));
                    RealtimeDatum dataToInsert = await inverter.GetRealTimeData();

                    try
                    {
                        _dbContext.RealtimeData.Add(dataToInsert);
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

        private (List<PvPlant>, List<dynamic>) GetData(){
            using (var scope = _serviceProvider.CreateScope())
            {
                List<PvPlant> plants;
                List<dynamic> details;
                var _cache = scope.ServiceProvider.GetRequiredService<IRedisCacheService>();
                plants = _cache.GetData<List<PvPlant>>("pv_analytics_plants")!;
                
                if (plants is null)
                {
                    plants = _dbContext.PvPlants.ToList();
                    _cache.SetData("pv_analytics_plants", plants);
                }
                
                details = _cache.GetData<List<dynamic>>("pv_anlytics_plants_details")!;

                if(details is null)
                {
                    details = _dbContext.HuaweiDetails.ToList<dynamic>();
                    _cache.SetData("pv_analytics_plants_details", plants);
                }

                return (plants, details);
            }
        }
    }
}