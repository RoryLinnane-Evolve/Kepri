using KepriAPI.Models.Tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NuGet.Protocol;
using Supabase;

namespace KepriAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InstallController : ControllerBase
    {
        private readonly Client _supabase;

        public InstallController(Client supabase)
        {
            _supabase = supabase;
        }

        [HttpGet]
        [Authorize]
        public async Task<IResult> Get(string install_id)
        {
            var response = await _supabase.From<Install>().Where(x => x.Id == install_id).Get();
            return Results.Ok(response.Models.FirstOrDefault().ToJson());
        }

        [HttpGet]
        [Authorize]
        [Route("GetAll")]
        public async Task<IActionResult> Get()
        {
            var response = await _supabase.From<Install>().Get();
            return Ok(response.Models.ToJson());
        }

        [HttpPost]
        [Authorize]
        public async Task<IResult> Post([FromBody] CreateInstallRequest install)
        {
            var response = await _supabase.From<Install>().Insert(new Install()
            {
                InstallerId = install.InstallerId,
                CustomerId = install.CustomerId,
                CreatedAt = DateTime.Now
            });
            return Results.Ok(response.Model.Id);
        }

        [HttpPut]
        [Authorize]
        public async Task<IResult> Put([FromBody] Install install)
        {
            var response = await _supabase.From<Install>().Update(install);
            return Results.Ok(response.Model.ToJson());
        }

        [HttpDelete]
        [Authorize]
        public async Task<IResult> Delete([FromBody] Install install)
        {
            var response = await _supabase.From<Install>().Delete(install);
            return Results.Ok(response);
        }
    }
}