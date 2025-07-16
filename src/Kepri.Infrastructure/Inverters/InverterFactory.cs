using System;
using System.Data.Common;
using System.Net.Http;
using System.Runtime.CompilerServices;
using Kepri.Domain.DBModels;
using Kepri.Domain.Entities;
using Kepri.Domain.Inverters;
using Kepri.Infrastructure.Caching;
using Kepri.Infrastructure.DB;
using Kepri.Infrastructure.Inverters.GenericModels;
using Kepri.Infrastructure.Inverters.Huawei;
using Kepri.Infrastructure.Inverters.Solis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql.Replication.PgOutput.Messages;
using Quartz;

namespace Kepri.Infrastructure.Inverters
{
    public class InverterFactory : IInverterFactory
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IRedisCacheService _cacheService;
        private readonly ILoggerFactory _loggerFactory;
        private readonly IConfiguration _configuration;
        private readonly Quartz.IScheduler _scheduler;
        private readonly KepriDBContext _dbContext;
        
        public InverterFactory(
            KepriDBContext dbContext,
            IHttpClientFactory httpClientFactory,
            IRedisCacheService cacheService,
            ILoggerFactory loggerFactory,
            IConfiguration configuration,
            IServiceProvider serviceProvider,
            IScheduler scheduler)
        {
            _dbContext = dbContext;
            _httpClientFactory = httpClientFactory;
            _cacheService = cacheService;
            _loggerFactory = loggerFactory;
            _configuration = configuration;
            var scope = serviceProvider.CreateScope();
            _scheduler = scheduler;
        }

        public IInverter CreateInverter(PvPlant plant)
        {
            var logger = _loggerFactory.CreateLogger($"Inverter_{plant.Id}");

            // Determine which type of inverter to create based on plant properties
            switch (plant.InverterTypeId)
            {
                case 1:
                    var huaweiDetails = _dbContext.HuaweiDetails.Where(x=>x.Id==plant.Id).FirstOrDefault();
                    if(huaweiDetails is null || huaweiDetails.IsNull())
                        return null!;
                    
                    return new HuaweiInverter(plant, _cacheService, logger, _configuration, _httpClientFactory, _scheduler, huaweiDetails);
                case 2:
                    var solisDetails = _dbContext.SolisDetails.Where(x=>x.Id==plant.Id).FirstOrDefault();
                    if(solisDetails is null || solisDetails.IsNull())
                        return null!;
                    
                    return new SolisInverter(plant,_cacheService,logger,_configuration, _httpClientFactory, solisDetails);
                default:
                    throw new ArgumentException($"Unsupported inverter type: {plant.InverterTypeId}", nameof(plant.InverterTypeId));
            }
        }

        public IInverter CreateInverter(PvPlant plant, object details)
        {
            var logger = _loggerFactory.CreateLogger($"Inverter_{plant.Id}");

            // Determine which type of inverter to create based on plant properties
            switch (plant.InverterTypeId)
            {
                case 1:
                    return new HuaweiInverter(plant, _cacheService, logger, _configuration, _httpClientFactory, _scheduler, (HuaweiDetail)details);
                case 2:
                    return new SolisInverter(plant,_cacheService,logger,_configuration, _httpClientFactory, (SolisDetail)details);
                default:
                    throw new ArgumentException($"Unsupported inverter type: {plant.InverterTypeId}", nameof(plant.InverterTypeId));
            }
        }

        public IInverter CreateInverter(Guid InverterId)
        {
            var plant = _dbContext.PvPlants.Where(x=>x.Id==InverterId).FirstOrDefault();
            if (plant is null || plant.IsNull())
                throw new Exception($"Plant with the id {InverterId} does not exist.");
            
            var logger = _loggerFactory.CreateLogger($"Inverter_{plant.Id}");

            // Determine which type of inverter to create based on plant properties
            switch (plant.InverterTypeId)
            {
                case 1:
                    var huaweiDetails = _dbContext.HuaweiDetails.Where(x=>x.Id==plant.Id).FirstOrDefault();
                    if(huaweiDetails is null || huaweiDetails.IsNull())
                        return null!;
                    
                    return new HuaweiInverter(plant, _cacheService, logger, _configuration, _httpClientFactory, _scheduler, huaweiDetails);
                case 2:
                    var solisDetails = _dbContext.SolisDetails.Where(x=>x.Id==plant.Id).FirstOrDefault();
                    if(solisDetails is null || solisDetails.IsNull())
                        return null!;
                    
                    return new SolisInverter(plant,_cacheService,logger,_configuration, _httpClientFactory, solisDetails);
                default:
                    throw new ArgumentException($"Unsupported inverter type: {plant.InverterTypeId}", nameof(plant.InverterTypeId));
            }
        }
    }
}