using System.Configuration;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Kepri.API.Models.Tables;
using Kepri.API.Models.Tables.PVPlant;
using Kepri.Domain.DBModels;
using Kepri.Domain.Entities;
using Kepri.Domain.Inverters;
using Kepri.Domain.Schemas.Requests;
using Kepri.Infrastructure.BackgroundJobs.Battery;
using Kepri.Infrastructure.DB;
using Kepri.Infrastructure.Extensions;
using Kepri.Infrastructure.Inverters;
using Kepri.Infrastructure.Services.PvPlants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;
using Microsoft.IdentityModel.Tokens;
using NuGet.Protocol;
using Quartz;
using Solcast.Models;
using Supabase;
using static Kepri.Infrastructure.Utils;

namespace Kepri.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PVPlantController : ControllerBase
    {
        private readonly ILogger<PVPlantController> _logger;
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly KepriDBContext _dbContext;
        private readonly IInverterFactory _inverterFactory;
        private readonly QuartzDbContext _quartxDbContext;
        private readonly IScheduler _scheduler;
        private readonly IPvPlantService _pvPlantService;
        public PVPlantController(
            ILogger<PVPlantController> logger, 
            IConfiguration configuration, 
            KepriDBContext dbContext, 
            IInverterFactory inverterFactory,
            QuartzDbContext quartzDbContext,
            IScheduler scheduler,
            IPvPlantService pvPlantService)
        {
            _logger = logger;
            _configuration = configuration;
            _httpClient = new HttpClient();
            _dbContext = dbContext;
            _inverterFactory = inverterFactory;
            _quartxDbContext = quartzDbContext;
            _scheduler=scheduler;
            _pvPlantService = pvPlantService;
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
                var response = await _dbContext.PvPlants.Where(
                    x=>x.Id == new Guid(plant_id) && 
                ).FirstOrDefaultAsync();
                return Results.Ok(response);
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
        [Route("ByInstallerId")]
        public async Task<IResult> GetByInstallerId(string installer_id)
        {
            try
            {
                var response = await _dbContext.PvPlants.Where(
                    x=>x.InstallerId == new Guid(installer_id)
                ).ToListAsync();
                return Results.Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Adds a plant to the db with the inverter specific details too
        /// </summary>
        /// <param name="plant"></param>
        /// <returns></returns>
        [HttpPost]
        [Authorize]
        public async Task<IResult> Post([FromBody] CreatePVPlantRequest plant)
        {
            try
            {
                if (plant.IsNull())
                    return Results.BadRequest("There were null fields in your request. Please check all required fields.");
                
                await _pvPlantService.CreatePvPlant(plant);
        
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating PV Plant: {Message}", ex.Message);
                return Results.Problem("An error occurred while creating the PV plant: " + ex.Message);
            }
        }

        /// <summary>
        /// Updates a PV plant in the database 
        /// </summary>
        /// <param name="plant"></param>
        /// <returns></returns>
        [HttpPut]
        [Authorize]
        public IResult Put([FromBody] UpdatePVPlantRequest plant)
        {
            try
            {
                _dbContext.Update((PvPlant)plant);
                switch (plant.InverterTypeId)
                {
                    case 1:
                        if (plant.HuaweiDetails!.IsNull())
                            break;

                        _dbContext.Update(new HuaweiDetail()
                        {
                            Id = plant.Id,
                            SystemCode = plant.HuaweiDetails.SystemCode,
                            UserName = plant.HuaweiDetails.UserName
                        });
                        break;
                    case 2:
                        if (plant.SolisDetails!.IsNull())
                            break;

                        _dbContext.Update(new SolisDetail()
                        {
                            Id = plant.Id,
                            SolisApiKey = plant.SolisDetails.SolisApiKey.EncryptSecret(),
                            SolisApiSecret = plant.SolisDetails.SolisApiSecret.EncryptSecret()
                        });
                        break;
                    default:
                        break;
                }

                _ = _dbContext.SaveChangesAsync();
                return Results.Ok();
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
                await _dbContext.PvPlants.Where(
                    x=>x.Id == new Guid(plant_id)
                ).ExecuteDeleteAsync();
                _dbContext.SaveChanges();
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