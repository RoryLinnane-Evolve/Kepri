using System.Data;
using KepriAPI.Models.Tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NuGet.Protocol;
using Supabase;
using Dapper;
using System.Security.Claims;
using KepriAPI.Models.Tables.Install;

namespace KepriAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InstallController : ControllerBase
    {
        private readonly IDbConnection _dbConnection;
        private readonly ILogger<InstallController> _logger;

        public InstallController(IDbConnection dbConnection, ILogger<InstallController> logger)
        {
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
        public async Task<IResult> Get(string id)
        {
            try
            {
                var response = _dbConnection.Query("SELECT * FROM installs WHERE customer_id = @user_id OR installer_id = @user_id AND install_id = @install_id",
                new {
                    user_id=new Guid(User.FindFirst(ClaimTypes.NameIdentifier)?.Value!),
                    install_id=id
                });
                return Results.Ok(response.ToJson());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Gets all the installs for a customer or installer
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [Route("GetAll")]
        [Authorize]
        public async Task<IActionResult> Get()
        {
            try
            {
                var result = _dbConnection.Query("SELECT * FROM installs WHERE customer_id = @id OR installer_id = @id", new {id=new Guid(User.FindFirst(ClaimTypes.NameIdentifier)?.Value!)});
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Problem(ex.Message);
            }
        }
        /// <summary>
        /// Gets all the installs for a customer or installer
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [Route("Admin/GetAll")]
        [Authorize(Policy ="admin")]
        public async Task<IActionResult> AdminGet()
        {
            try
            {
                var result = _dbConnection.Query("SELECT * FROM installs");
                return Ok(result);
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
                string sql = @"
                SELECT 
                    installs.id AS install_id,
                    installs.installer_id,
                    installs.customer_id,
                    installs.created_at,
                    installs.licensed,
                    installs.expiry_date,
                    latest_income.day_income AS rev_gen, -- Get latest day_income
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
                    SELECT latitude, longitude, name, address, id AS plant_id
                    FROM pv_plants
                    WHERE pv_plants.install_id = installs.id
                    ORDER BY created_at ASC
                    LIMIT 1
                ) AS first_plant ON true
                LEFT JOIN LATERAL (
                    SELECT day_income
                    FROM realtime_data
                    WHERE realtime_data.plant_id = first_plant.plant_id
                    ORDER BY timestamp DESC
                    LIMIT 1
                ) AS latest_income ON true
                WHERE installs.installer_id = @installer_id
                GROUP BY installs.id, installs.installer_id, installs.customer_id, installs.created_at, 
                        installs.licensed, installs.expiry_date, customers.name, 
                        first_plant.latitude, first_plant.longitude, first_plant.name, first_plant.address, 
                        latest_income.day_income;
                ";
                var response = _dbConnection.Query(sql, new { installer_id });
                return Results.Ok(response.ToList());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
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
                var response = _dbConnection.Query(@"INSERT INTO installs(installer_id, customer_id) VALUES(@installer_id, @customer_id) RETURNING *;", 
                    new {
                        installer_id=install.InstallerId, 
                        customer_id=install.CustomerId
                    }
                );
                return Results.Ok(response.ToJson());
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
                var response = _dbConnection.Query("UPDATE installs SET customer_id=@customer_id, installer_id=@installer_id WHERE id=@id RETURNING *;", 
                    new {
                        customer_id=install.CustomerId, 
                        installer_id=install.InstallerId, 
                        id=install.Id
                    }
                );
                return Results.Ok(response.ToJson());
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
                _dbConnection.Query("DELETE FROM installs WHERE install_id=@install_id", new {install_id});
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