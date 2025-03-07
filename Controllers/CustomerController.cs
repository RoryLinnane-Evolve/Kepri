using KepriAPI.Models.Tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NuGet.Protocol;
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
            return Results.Ok(response.Models.FirstOrDefault().ToJson());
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
            var response = await _supabase.From<Customer>().Get();
            return Results.Ok(response.Models.ToJson());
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
                    Id=session.User.Id,
                    Name=new_customer.Name,
                    CreatedAt=DateTime.Now
                });
            } else{
                return Results.Problem(session.ToJson());
            }

            return Results.Ok(session.ToJson());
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
            var response = await _supabase.From<Customer>().Update(customer);
            return Results.Ok(response.Models.FirstOrDefault().ToJson());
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
            //Delets the plants relating to it aswell as the customer
            await _supabase.From<Customer>().Where(x=>x.Id==customer_id).Delete();
            return Results.Ok();
        }
    }
}