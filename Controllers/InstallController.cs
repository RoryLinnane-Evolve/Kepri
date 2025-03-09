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

        /// <summary>
        /// Gets the install based on the install id
        /// </summary>
        /// <param name="install_id"></param>
        /// <returns></returns>
        [HttpGet]
        [Authorize]
        public async Task<IResult> Get(string install_id)
        {
            var response = await _supabase.From<Install>().Where(x => x.Id == install_id).Get();
            return Results.Ok(response.Model.ToJson());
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
            var response = await _supabase.From<Install>().Get();
            return Ok(response.Models.ToJson());
        }

        /// <summary>
        /// Gets all the installs based on the installers id
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [Authorize]
        [Route("ByInstallerId")]
        public async Task<IActionResult> GetByInstallerId(string installer_id)
        {
            var response = await _supabase.Rpc("get_installs_by_installer", new Dictionary<string, object> { { "installer_id_param", installer_id} });
            return Ok(response.Content);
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
            var response = await _supabase.From<Install>().Insert(new Install()
            {
                InstallerId = install.InstallerId,
                CustomerId = install.CustomerId,
                CreatedAt = DateTime.Now
            });
            return Results.Ok(response.Model.ToJson());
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
            var response = await _supabase.From<Install>().Update(install);
            return Results.Ok(response.Model.ToJson());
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
            //Then deletes the install while also deleting plants of this install using cascade delete 
            await _supabase.From<Install>().Where(x => x.Id == install_id).Delete();
            return Results.Ok();
        }
    }
}