using System;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace Kepri.Infrastructure.GeoApify;

public class GeoApifyService : IGeoApifyService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    public GeoApifyService(IConfiguration configuration){
        _httpClient = new(){
            BaseAddress=new Uri("https://api.geoapify.com/v1")
        };
        _configuration = configuration;
    }
    /// <summary>
    /// Gets the description of the location provided in the latitude and longitude columns
    /// </summary>
    /// <param name="latitude"></param>
    /// <param name="longitude"></param>
    /// <param name="configuration"></param>
    /// <param name="httpClient"></param>
    /// <returns></returns>
    public async Task<string> GetLocationDescription(
        double? latitude, 
        double? longitude
    ){
        string apikey = _configuration["Geoapify:ApiKey"]!;
        var geoApiUrl = $"/geocode/reverse?lat={latitude}&lon={longitude}&apiKey={apikey}";
        var response = await _httpClient.GetAsync(geoApiUrl);

        if (response.IsSuccessStatusCode)
        {
            var responseContent = await response.Content.ReadAsStringAsync();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var geoLocationResponse = JsonSerializer.Deserialize<GeoLocationResponse>(responseContent, options);

            return geoLocationResponse?.Features?.FirstOrDefault()?.Properties?.City ?? "Unknown";
        }
        return "Unknown";
    }
}
