using System;
using System.Net.Http;
using Kepri.Domain.Entities;
using Kepri.Domain.Inverters;
using Kepri.Infrastructure.Caching;
using Kepri.Infrastructure.Inverters.GenericModels;
using Kepri.Infrastructure.Inverters.Huawei;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Kepri.Infrastructure.Inverters
{
    public class InverterFactory : IInverterFactory
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IRedisCacheService _cacheService;
        private readonly ILoggerFactory _loggerFactory;
        private readonly IConfiguration _configuration;

        public InverterFactory(
            IHttpClientFactory httpClientFactory,
            IRedisCacheService cacheService,
            ILoggerFactory loggerFactory,
            IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _cacheService = cacheService;
            _loggerFactory = loggerFactory;
            _configuration = configuration;
        }

        public IInverter CreateInverter(PVPlant plant)
        {
            
            
            var logger = _loggerFactory.CreateLogger($"Inverter_{plant.Id}");

            // Determine which type of inverter to create based on plant properties
            switch (plant.InverterTypeId)
            {
                case 1:
                    return new HuaweiInverter(plant,_cacheService,logger,_configuration, _httpClientFactory);
                
                default:
                    throw new ArgumentException($"Unsupported inverter type: {plant.InverterTypeId}", nameof(plant.InverterTypeId));
            }
        }
    }
}