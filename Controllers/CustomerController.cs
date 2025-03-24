using KepriAPI.Models.Tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NuGet.Protocol;
using Supabase;
using Supabase.Gotrue;

namespace KepriAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CustomerController : ControllerBase
    {
        private readonly Supabase.Client _supabase;
        private readonly ILogger<CustomerController> _logger;

        public CustomerController(Supabase.Client supabase, ILogger<CustomerController> logger)
        {
            _supabase = supabase;
            _logger=logger;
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
                var response = await _supabase.From<Customer>().Where(x => x.Id == customer_id).Get();
                return Results.Ok(response.Models.FirstOrDefault().ToJson());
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
        [Authorize]
        [Route("GetAll")]
        public async Task<IResult> Get()
        {
            try
            {
                var response = await _supabase.From<Customer>().Get();
                return Results.Ok(response.Models.ToJson());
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

                if (session is not null)
                {
                    await _supabase.From<Customer>().Insert(new Customer()
                    {
                        Id = session.User.Id,
                        Name = new_customer.Name,
                        CreatedAt = DateTime.Now
                    });
                }
                else
                {
                    return Results.Problem(session.ToJson());
                }

                return Results.Ok(new {userId=session.User.Id});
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