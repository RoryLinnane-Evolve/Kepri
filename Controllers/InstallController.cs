using System.Data;
using KepriAPI.Models.Tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NuGet.Protocol;
using Supabase;
using Dapper;

namespace KepriAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InstallController : ControllerBase
    {
        private readonly Client _supabase;
        private readonly IDbConnection _dbConnection;
        private readonly ILogger<InstallController> _logger;

        public InstallController(Client supabase, IDbConnection dbConnection, ILogger<InstallController> logger)
        {
            _supabase = supabase;
            _dbConnection = dbConnection;
            _logger = logger;
        }

        /// <summary>
        /// Gets the install based on the install id
        /// </summary>
        /// <param name="install_id"></param>
        /// <returns></returns>
        [HttpGet]
        [Authorize]
        public async Task<IResult> Get(string install_id)
        {
            try
            {
                var response = await _supabase.From<Install>().Where(x => x.Id == install_id).Get();
                return Results.Ok(response.Model.ToJson());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Gets all the install
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [Authorize]
        [Route("GetAll")]
        public async Task<IActionResult> Get()
        {
            try
            {
                var response = await _supabase.From<Install>().Get();
                return Ok(response.Models.ToJson());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Problem(ex.Message);
            }
        }

        /// <summary>
        /// Gets all the installs based on the installers id
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [Authorize]
        [Route("ByInstallerId")]
        public async Task<IResult> GetByInstallerId(Guid installer_id)
        {
            try
            {
                Random r = new Random();
                _dbConnection.Open();
                int rev_gen = r.Next(0, 1000);
                string sql = @"
                SELECT 
                    installs.id AS install_id,
                    installs.installer_id,
                    installs.customer_id,
                    installs.created_at,
                    installs.licensed,
                    installs.expiry_date,
                    @rev_gen AS rev_gen,
                    customers.name AS customer_name,
                    COUNT(pv_plants.id) AS pv_plants_count,
                    first_plant.latitude AS first_plant_latitude,
                    first_plant.longitude AS first_plant_longitude,
                    first_plant.address AS first_plant_address,
                    first_plant.name AS first_plant_name
                FROM installs
                JOIN customers ON installs.customer_id = customers.id
                LEFT JOIN pv_plants ON installs.id = pv_plants.install_id
                LEFT JOIN LATERAL (
                    SELECT latitude, longitude, name, address
                    FROM pv_plants
                    WHERE pv_plants.install_id = installs.id
                    ORDER BY created_at ASC
                    LIMIT 1
                ) AS first_plant ON true
                WHERE installs.installer_id = @installer_id
                GROUP BY installs.id, installs.installer_id, installs.customer_id, installs.created_at, 
                        installs.licensed, installs.expiry_date,  customers.name, 
                        first_plant.latitude, first_plant.longitude, first_plant.name, first_plant.address;
                ";
                var response = _dbConnection.Query(sql, new { installer_id, rev_gen });
                return Results.Ok(response.ToList());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
            finally
            {
                _dbConnection.Close();
            }
        }

        /// <summary>
        /// Adds an install to the database
        /// </summary>
        /// <param name="install"></param>
        /// <returns></returns>
        [HttpPost]
        [Authorize]
        public async Task<IResult> Post([FromBody] CreateInstallRequest install)
        {
            try
            {
                var response = await _supabase.From<Install>().Insert(new Install()
                {
                    InstallerId = install.InstallerId,
                    CustomerId = install.CustomerId,
                    CreatedAt = DateTime.Now
                });
                return Results.Ok(response.Model.ToJson());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Updates an install in the db
        /// </summary>
        /// <param name="install"></param>
        /// <returns></returns>
        [HttpPut]
        [Authorize]
        public async Task<IResult> Put([FromBody] Install install)
        {
            try
            {
                var response = await _supabase.From<Install>().Update(install);
                return Results.Ok(response.Model.ToJson());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Deletes an install in the db by the install id. ***WARNING. THIS DELETES ALL THE PLANTS OF THE INSTALL TOO***
        /// </summary>
        /// <param name="install_id"></param>
        /// <returns></returns>
        [HttpDelete]
        [Authorize]
        public async Task<IResult> Delete(string install_id)
        {
            try
            {
                await _supabase.From<Install>().Where(x => x.Id == install_id).Delete();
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