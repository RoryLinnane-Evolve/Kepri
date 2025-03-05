using KepriAPI.Models.Tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supabase;

namespace KepriAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CustomerController : ControllerBase
    {
        private readonly Client _supabase;

        public CustomerController(Client supabase)
        {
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
            var response = await _supabase.From<Customer>().Where(x=>x.Id==customer_id).Get();
            return Results.Ok();
        }

        /// <summary>
        /// Gets all of the Customers
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [Authorize]
        public async Task<IResult> Get()
        {
            var response = await _supabase.From<Customer>().Get();
            return Results.Ok(response.Models);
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
            var session = await _supabase.Auth.SignUp(new_customer.Email, new_customer.Password);
            
            if(session is not null)
            {
                await _supabase.From<Customer>().Insert(new Customer(){
                    Id=session.User!.Id!,
                    Name=new_customer.Name
                });
            } else{
                return Results.Problem(session.ToString());
            }

            return Results.Ok(session);
        }
        [HttpPut]
        [Authorize]
        public async Task<IResult> Put([FromBody] PVPlant plant)
        {
            return Results.Ok();
        }

        [HttpDelete]
        [Authorize]
        public async Task<IResult> Delete(string plant_id)
        {
            return Results.Ok();
        }
    }
}