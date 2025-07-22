using System.Data;
using System.Security.Claims;
using Dapper;
using Kepri.Domain.DBModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kepri.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CustomerController(ILogger<CustomerController> logger, IDbConnection dbConnection)
        : ControllerBase
    {
        /// <summary>
        /// Gets a customer by the customers id
        /// </summary>
        /// <param name="customer_id"></param>
        /// <returns></returns>
        [HttpGet]
        [Authorize]
        public async Task<IResult> Get(string customer_id)
        {
            try
            {
                var result = await dbConnection.QueryAsync(
                    @"SELECT * FROM auth.users 
                    JOIN customers ON auth.users.id = customers.id 
                    WHERE auth.users.id=@id",
                    new { 
                        id = new Guid(customer_id) 
                    }
                );
                
                return Results.Ok(result);
            }
            catch (Exception ex)
            {
                logger.LogError("Error when selecting the customer from the database.\nError: {0}", ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        [HttpGet("GetSelf")]
        [Authorize]
        public async Task<IResult> GetSelf()
        {
            try
            {
                var result = await dbConnection.QueryAsync(
                    @"SELECT * FROM auth.users 
                    JOIN customers ON auth.users.id = customers.id 
                    WHERE auth.users.id=@id",
                     new
                     {
                         id = new Guid(User.FindFirst(ClaimTypes.NameIdentifier)?.Value!)
                     }
                );
                return Results.Ok(result);
            }
            catch (Exception ex)
            {
                logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Gets all of the Customers
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [Authorize(Policy = "admin")]
        [Route("GetAll")]
        public async Task<IResult> Get()
        {
            try
            {
                var response = await dbConnection.QueryAsync("SELECT * FROM auth.users JOIN customers ON auth.users.id = customers.id");
                return Results.Ok(response);
            }
            catch (Exception ex)
            {
                logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Inserts a new User with the customer data too
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        [Authorize]
        public IResult Post()
        {
            try
            {
                return Results.Ok(new { userId = "session.User.Id" });
            }
            catch (Exception ex)
            {
                logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Updates a customer in the database
        /// </summary>
        /// <param name="customer"></param>
        /// <returns></returns>
        [HttpPut]
        [Authorize]
        public async Task<IResult> Put([FromBody] Customer customer)
        {
            try
            {
                var result = await dbConnection.ExecuteAsync(
                    "UPDATE customers SET name = @name, phone = @phone WHERE id = @id",
                    new { 
                        id = customer.Id,
                        name = customer.Name,
                    }
                );

                if (result == 0)
                {
                    return Results.NotFound();
                }

                return Results.Ok();
            }
            catch (Exception ex)
            {
                logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Deletes a customer from the database ***WARNING. THIS DELETES ALL INSTALLS AND PLANTS RELATED TO THIS USER***
        /// </summary>
        /// <param name="customer_id"></param>
        /// <returns></returns>
        [HttpDelete]
        [Authorize]
        public IResult Delete(string customer_id)
        {
            try
            {
                return Results.Ok();
            }
            catch (Exception ex)
            {
                logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }
    }
}