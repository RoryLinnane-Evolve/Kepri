// using System.Text;
// using KepriAPI.Models.Inverter.Requests;
// using KepriAPI.Models.Tables.PVPlant;
// using KepriAPI.Services.Caching;

// namespace KepriAPI.Models.Inverters.Huawei;

// public class HuaweiInverter : IInverter
// {
//     private readonly IRedisCacheService _cache;
//     private readonly IHttpClientFactory _httpClientFactory;
//     private readonly IConfiguration _configuration;
//     private readonly ILogger<HuaweiInverter> _logger;
//     private readonly PVPlant _plant;

//     public HuaweiInverter(
//         PVPlant plant,
//         IRedisCacheService cache,
//         IHttpClientFactory httpClientFactory,
//         IConfiguration configuration,
//         ILogger<HuaweiInverter> logger)
//     {
//         _plant = plant;
//         _cache = cache;
//         _httpClientFactory = httpClientFactory;
//         _configuration = configuration;
//         _logger = logger;
//     }
//     public double GetCurrentSOC()
//     {
//         throw new NotImplementedException();
//     }

//     public double GetDesiredSOC()
//     {
//         throw new NotImplementedException();
//     }

//     public double GetForecastPower()
//     {
//         throw new NotImplementedException();
//     }

//     public RealTimeData GetRealTimeData()
//     {
//         throw new NotImplementedException();
//     }

//     public void SetChargeOrDischargeTimes()
//     {
//         throw new NotImplementedException();
//     }

//     public async void SetWorkingMode()
//     {
//         try{
//             string key = $"XSRF_{plant.Id}";

//             // string XSRFTOKEN = _cache.GetData<string>(key)!;
//             if (XSRFTOKEN is null)
//             {
//                 XSRFTOKEN = Utils.GetInverterToken(_configuration["CianLogin:userName"]!, _configuration["CianLogin:systemCode"]!, _httpClient);
//                 _cache.SetData(key, XSRFTOKEN);
//             }
//             StringContent content = new StringContent(workingMode.ToJson(), Encoding.UTF8, "application/json");
//             content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);
//             var response = await _httpClient.PostAsync($"https://{plant.IpAddress}:27200/rest/openapi/pvms/nbi/v1/control/battery/mode/async-task", content);
//             if(!response.IsSuccessStatusCode){
//                 _logger.LogError($"Error when setting the` working mode of the inverter of plant {plant.Id} : {plant.Name}.\nHttpRequest returned a failure code: {response.Content.ReadAsStringAsync().Result}.");
//                 return;
//             }
//             _logger.LogInformation($"Set working mode of plant {plant.Id} : {plant.Name}. response: {response.Content.ReadAsStringAsync().Result}");
            
//         } catch (Exception ex){
//             _logger.LogError(ex, $"Error when setting the working mode of the inverter of plant {plant.Id} : {plant.Name}., ");
//         }
//     }

//     public Task SetWorkingMode(WorkingModeRequest workingMode)
//     {
//         throw new NotImplementedException();
//     }
// }