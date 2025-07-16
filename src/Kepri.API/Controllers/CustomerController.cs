using System.Data;
using System.Security.Claims;
using Dapper;
using Kepri.API.Models.Tables;
using Kepri.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NuGet.Protocol;
using Solcast.Models;
using Supabase;


namespace Kepri.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CustomerController : ControllerBase
    {
        private readonly ILogger<CustomerController> _logger;
        private readonly IDbConnection _dbConnection;
        private readonly Supabase.Client _supabase;
        public CustomerController(ILogger<CustomerController> logger, IDbConnection dbConnection, Client supabase)
        {
            _logger = logger;
            _dbConnection = dbConnection;
            _supabase = supabase;
        }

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
                var result = await _dbConnection.QueryAsync(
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
                _logger.LogError(ex.Message, "Error when selecting the customer from the database.");
                return Results.Problem(ex.Message);
            }
        }

        [HttpGet("GetSelf")]
        [Authorize]
        public async Task<IResult> GetSelf()
        {
            try
            {
                var result = await _dbConnection.QueryAsync(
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
                _logger.LogError(ex.Message);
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
                var response = await _dbConnection.QueryAsync("SELECT * FROM auth.users JOIN customers ON auth.users.id = customers.id");
                return Results.Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Inserts a new User with the customer data too
        /// </summary>
        /// <param name="new_customer"></param>
        /// <returns></returns>
        [HttpPost]
        [Authorize]
        public async Task<IResult> Post([FromBody] CreateCustomerRequest new_customer)
        {
            try
            {
                var session = await _supabase.Auth.SignUp(new_customer.Email, new_customer.Password);

                if (session!.User!.Id is not null)
                {
                    await _supabase.From<Customer>().Insert(new Customer()
                    {
                        Id = session.User.Id,
                        Name = new_customer.Name,
                        CreatedAt = DateTime.Now
                    });
                    _dbConnection.Query("INSERT INTO user_roles VALUES(@userId, 1)", new
                    {
                        userId = session.User.Id
                    });
                }
                else
                {
                    return Results.Problem(session.ToJson());
                }

                return Results.Ok(new { userId = session.User.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Updates a plant in the database
        /// </summary>
        /// <param name="plant"></param>
        /// <returns></returns>
        [HttpPut]
        [Authorize]
        public async Task<IResult> Put([FromBody] Customer customer)
        {
            try
            {
                var response = await _supabase.From<Customer>().Update(customer);
                return Results.Ok(response.Models.FirstOrDefault().ToJson());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Deletes a plant from the database ***WARNING. THIS DELETES ALL INSTALLS AND PLANTS RELATED TO THIS USER***
        /// </summary>
        /// <param name="customer_id"></param>
        /// <returns></returns>
        [HttpDelete]
        [Authorize]
        public async Task<IResult> Delete(string customer_id)
        {
            try
            {
                await _supabase.From<Customer>().Where(x => x.Id == customer_id).Delete();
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