using KepriAPI.Models.Tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supabase;

namespace KepriAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InstallerController : ControllerBase
    {
        private readonly Client _supabase;

        public InstallerController(Client supabase)
        {
            _supabase = supabase;
        }

        /// <summary>
        /// Gets an installer by the installers id
        /// </summary>
        /// <param name="installer_id"></param>
        /// <returns></returns>
        // [HttpGet]
        // [Authorize]
        // public async Task<IResult> Get(string installer_id)
        // {
        //     var response = await _supabase.From<Installer>().Where(x=>x.Id==installer_id).Get();
        //     return Results.Ok(response.Models.FirstOrDefault());
        // }

        /// <summary>
        /// Gets all of the installers
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [Authorize]
        public async Task<IResult> Get()
        {
            var response = await _supabase.From<Installer>().Get();
            return Results.Ok(response.Models);
        }

        /// <summary>
        /// Inserts a new User with the installer data too
        /// </summary>
        /// <param name="new_installer"></param>
        /// <returns></returns>
        [HttpPost]
        [Authorize]
        public async Task<IResult> InstallerSignUp([FromBody] CreateInstallerRequest new_installer)
        {
            var session = await _supabase.Auth.SignUp(new_installer.Email, new_installer.Password);
            
            if(session is not null)
            {
                await _supabase.From<Installer>().Insert(new Installer(){
                    Id=session.User!.Id!,
                    CompanyName=new_installer.CompanyName,
                    RepresentativeName = new_installer.RepresentativeName,
                    RegistrationId = new_installer.RegistrationId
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
        public async Task<IResult> Delete(string installer_id)
        {
            return Results.Ok();
        }
    }
}