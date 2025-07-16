using Kepri.Infrastructure.DB;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Quartz;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Kepri.Infrastructure.BackgroundJobs.Battery
{
    public class QuartzJobInitializerService : IHostedService
    {
        private readonly IScheduler _scheduler;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<QuartzJobInitializerService> _logger;

        public QuartzJobInitializerService(
            IScheduler scheduler,
            IServiceScopeFactory scopeFactory,
            ILogger<QuartzJobInitializerService> logger)
        {
            _scheduler = scheduler;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var kepriDbContext = scope.ServiceProvider.GetRequiredService<KepriDBContext>();

                // Select unique start times from PvPlants in the database
                var startTimes = await kepriDbContext.PvPlants
                    .Select(p => p.NightRateStart)
                    .Distinct()
                    .ToListAsync(cancellationToken);
 
                foreach (var time in startTimes)
                {
                    var map = new JobDataMap
                    {
                        { "time", time }
                    };

                    var key = Guid.NewGuid();

                    var job = JobBuilder.Create<ChargingPlannerJob>()
                        .WithIdentity($"job-{key}-{time}")
                        .SetJobData(map)
                        .Build();

                    var trigger = TriggerBuilder.Create()
                        .WithIdentity($"trigger-{key}-{time}")
                        .StartNow()
                        .WithSchedule(CronScheduleBuilder.DailyAtHourAndMinute(time.Hour, time.Minute))
                        .Build();

                    await _scheduler.ScheduleJob(job, trigger, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error initializing Quartz jobs: {Message}", ex.Message);
            }
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            // Cleanup logic if needed
            return Task.CompletedTask;
        }
    }
}