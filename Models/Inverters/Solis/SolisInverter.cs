using System.Text;
using KepriAPI.Models.Inverter.Requests;
using KepriAPI.Models.Tables.PVPlant;
using KepriAPI.Services.Caching;

namespace KepriAPI.Models.Inverters.Solis;

public class SolisInverter : IInverter
{
    private readonly IRedisCacheService _cache;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<SolisInverter> _logger;
    private readonly PVPlant _plant;

    public SolisInverter(
        PVPlant plant,
        IRedisCacheService cache,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<SolisInverter> logger)
    {
        _plant = plant;
        _cache = cache;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public double GetCurrentSOC()
    {
        throw new NotImplementedException();
    }

    public double GetDesiredSOC()
    {
        throw new NotImplementedException();
    }

    public double GetForecastPower()
    {
        throw new NotImplementedException();
    }

    public RealTimeData GetRealTimeData()
    {
        throw new NotImplementedException();
    }

    public void SetChargeOrDischargeTimes()
    {
        throw new NotImplementedException();
    }

    public async void SetWorkingMode()
    {
        // try {
        //     var httpClient = _httpClientFactory.CreateClient();
        //     string key = $"SOLIS_TOKEN_{_plant.Id}";
            
        //     // Get cached token or authenticate
        //     string authToken = _cache.GetData<string>(key);
        //     if (string.IsNullOrEmpty(authToken))
        //     {
        //         // Replace with actual Solis authentication
        //         authToken = await SolisUtils.GetAuthToken(
        //             _configuration["SolisLogin:Username"], 
        //             _configuration["SolisLogin:Password"], 
        //             httpClient);
                    
        //         // Cache the token
        //         _cache.SetData(key, authToken,);
        //     }
            
        //     // Prepare the request for Solis API
        //     var content = new StringContent(workingMode.ToJson(), Encoding.UTF8, "application/json");
        //     httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {authToken}");
            
        //     // Adjust the endpoint based on Solis API documentation
        //     var response = await httpClient.PostAsync(
        //         $"https://api.soliscloud.com/api/v1/inverters/{_plant.PlantCodes}/battery/mode", 
        //         content);
                
        //     if (!response.IsSuccessStatusCode) {
        //         _logger.LogError($"Error setting working mode for Solis inverter {_plant.Id}: {await response.Content.ReadAsStringAsync()}");
        //         return;
        //     }
            
        //     _logger.LogInformation($"Successfully set working mode for Solis inverter {_plant.Id}");
            
        // } catch (Exception ex) {
        //     _logger.LogError(ex, $"Exception setting working mode for Solis inverter {_plant.Id}");
        // }
    }

    public Task SetWorkingMode(WorkingModeRequest workingMode)
    {
        throw new NotImplementedException();
    }
}