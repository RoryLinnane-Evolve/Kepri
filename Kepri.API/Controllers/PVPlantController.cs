using System.Configuration;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Kepri.API.Models.Tables;
using Kepri.API.Models.Tables.PVPlant;
using Kepri.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NuGet.Protocol;
using Supabase;

namespace Kepri.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PVPlantController : ControllerBase
    {
        private readonly Client _supabase;
        private readonly ILogger<PVPlantController> _logger;
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public PVPlantController(Client supabase, ILogger<PVPlantController> logger, IConfiguration configuration)
        {
            _supabase = supabase;
            _logger = logger;
            _configuration = configuration;
            _httpClient = new HttpClient();
        }

        /// <summary>
        /// Gets a plant by the plant Id
        /// </summary>
        /// <param name="plant_id"></param>
        /// <returns></returns>
        [HttpGet]
        [Authorize]
        public async Task<IResult> Get(string plant_id)
        {
            try
            {
                var response = await _supabase.From<PVPlant>().Where(x => x.Id == plant_id).Get();
                return Results.Ok(response.Model.ToJson());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Gets all the plants related to an install by the id 
        /// </summary>
        /// <param name="install_id"></param>
        /// <returns></returns>
        [HttpGet]
        [Authorize]
        [Route("ByInstallId")]
        public async Task<IResult> GetByInstallId(string install_id)
        {
            try
            {
                var response = await _supabase.From<PVPlant>().Where(x => x.InstallId == install_id).Get();
                return Results.Ok(response.Models.ToJson());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Adds a plant to the db
        /// </summary>
        /// <param name="plant"></param>
        /// <returns></returns>
        [HttpPost]
        [Authorize]
        public async Task<IResult> Post([FromBody] CreatePVPlantRequest plant)
        {
            if (plant is null)
            {
                return Results.BadRequest("Plant contains null values.");
            }

            try
            {
                // Create the PVPlant object to insert
                var plantToInsert = new PVPlant
                {
                    Latitude = plant.Latitude,
                    Longitude = plant.Longitude,
                    IpAddress = plant.IpAddress,
                    SolcastApiKey = plant.SolcastApiKey,
                    SolcastResourceId = plant.SolcastResourceId,
                    PlantCodes = plant.PlantCodes,
                    InstallId = plant.InstallId,
                    Name = plant.Name,
                    Azimuth = plant.Azimuth,
                    Tilt = plant.Tilt,
                    InverterCapacityAC = plant.InverterCapacityAC,
                    PanelsCapacityDC = plant.PanelsCapacityDC,
                    BatteryCapacity = plant.BatteryCapacity,
                    BatteryChargeRate = plant.BatteryChargeSpeed,
                    BatteryDischargeRate = plant.BatteryDischargeSpeed,
                    CreatedAt = DateTime.Now
                };

                // Fetch the address using Geoapify API
                string apikey = _configuration["Geoapify:ApiKey"]!;
                var geoApiUrl = $"https://api.geoapify.com/v1/geocode/reverse?lat={plant.Latitude}&lon={plant.Longitude}&apiKey={apikey}";
                var response = await _httpClient.GetAsync(geoApiUrl);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var geoLocationResponse = JsonSerializer.Deserialize<GeoLocationResponse>(responseContent, options);

                    plantToInsert.Address = geoLocationResponse?.Features?.FirstOrDefault()?.Properties?.City ?? "";
                }
                else
                {
                    plantToInsert.Address = "";
                }

                // Insert the plant into the database
                var result = await _supabase.From<PVPlant>().Insert(plantToInsert);

                if (result.Model is not null)
                {
                    return Results.Ok(result.Model.Id);
                }

                return Results.Problem("Error adding to the database.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the PV plant.");
                return Results.Problem("An unexpected error occurred.");
            }
        }

        /// <summary>
        /// Updates a PV plant in the database 
        /// </summary>
        /// <param name="plant"></param>
        /// <returns></returns>
        [HttpPut]
        [Authorize]
        public async Task<IResult> Put([FromBody] PVPlant plant)
        {
            try
            {
                var response = await _supabase.From<PVPlant>().Update(plant);
                return Results.Ok(response.Model.ToJson());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Deletes a plant from the db based on the plant id
        /// </summary>
        /// <param name="plant_id"></param>
        /// <returns></returns>
        [HttpDelete]
        [Authorize]
        public async Task<IResult> Delete(string plant_id)
        {
            try
            {
                await _supabase.From<PVPlant>().Where(x => x.Id == plant_id).Delete();
                return Results.Ok(plant_id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Deletes the all the plants associated with the given install id
        /// </summary>
        /// <param name="install_id"></param>
        /// <returns></returns>
        [HttpDelete]
        [Authorize]
        [Route("ByInstallId")]
        public async Task<IResult> DeleteByInstall(string install_id)
        {
            try
            {
                await _supabase.From<PVPlant>().Where(x => x.InstallId == install_id).Delete();
                return Results.Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }
    }
    public class GeoLocationResponse
    {
        [JsonPropertyName("features")]
        public List<Feature> Features { get; set; } = default!;
    }

    public class Feature
    {
        [JsonPropertyName("properties")]
        public Properties Properties { get; set; } = default!;
    }

    public class Properties
    {
        [JsonPropertyName("city")]
        public string City { get; set; } = default!;

        [JsonPropertyName("formatted")]
        public string FormattedAddress { get; set; } = default!;
    }
}