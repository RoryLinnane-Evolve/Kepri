using System.Net.WebSockets;
using System.Security.Claims;
using System.Threading.Tasks;
using KepriAPI.Models.Tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NuGet.Protocol;
using Supabase;

namespace KepriAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PVPlantController : ControllerBase
    {
        private readonly Client _supabase;
        private readonly ILogger<PVPlantController> _logger;

        public PVPlantController(Client supabase, ILogger<PVPlantController> logger)
        {
            _supabase = supabase;
            _logger = logger;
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
            try
            {
                var response = await _supabase.From<PVPlant>().Insert(new PVPlant()
                {
                    Latitude = plant.Latitude,
                    Longitude = plant.Longitude,
                    IpAddress = plant.IpAddress,
                    SolcastApiKey = plant.SolcastApiKey,
                    SolcastResourceId = plant.SolcastResourceId,
                    PlantCodes = plant.PlantCodes,
                    InstallId = plant.InstallId,
                    Name = plant.Name,
                    Address=plant.Address,
                    Azimuth = plant.Azimuth,
                    Tilt = plant.Tilt,
                    InverterCapacityAC = plant.InverterCapacityAC,
                    PanelsCapacityDC = plant.PanelsCapacityDC,
                    BatteryCapacity = plant.BatteryCapacity,
                    BatteryChargeRate = plant.BatteryChargeSpeed,
                    BatteryDischargeRate = plant.BatteryDischargeSpeed,
                    CreatedAt = DateTime.Now
                });
                return Results.Ok(response.Model.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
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
}