using Kepri.API.Models.Tables;
using Kepri.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NuGet.Protocol;
using Supabase;

namespace Kepri.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InstallerController : ControllerBase
    {
        private readonly Client _supabase;
        private readonly ILogger<InstallerController> _logger;

        public InstallerController(Client supabase, ILogger<InstallerController> logger)
        {
            _logger = logger;
            _supabase = supabase;
        }

        /// <summary>
        /// Gets an installer by the installers id
        /// </summary>
        /// <param name="installer_id"></param>
        /// <returns></returns>
        [HttpGet]
        [Authorize]
        public async Task<IResult> Get(string installer_id)
        {
            try
            {
                var response = await _supabase.From<Installer>().Where(x => x.Id == installer_id).Get();
                return Results.Ok(response.Model.ToJson());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Gets all of the installers
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [Authorize]
        [Route("GetAll")]
        public async Task<IResult> Get()
        {
            try
            {
                var response = await _supabase.From<Installer>().Get();
                return Results.Ok(response.Models.ToJson());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Inserts a new User with the installer data too
        /// </summary>
        /// <param name="new_installer"></param>
        /// <returns></returns>
        [HttpPost]
        [Authorize]
        public async Task<IResult> Post([FromBody] CreateInstallerRequest new_installer)
        {
            try
            {
                var session = await _supabase.Auth.SignUp(new_installer.Email, new_installer.Password);

                if (session is not null)
                {
                    await _supabase.From<Installer>().Insert(new Installer()
                    {
                        Id = session.User!.Id!,
                        CompanyName = new_installer.CompanyName,
                        RepresentativeName = new_installer.RepresentativeName,
                        RegistrationId = new_installer.RegistrationId
                    });
                }
                else
                {
                    return Results.Problem();
                }
                return Results.Ok(session);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.BadRequest(ex.Message.ToString());
            }
        }

        /// <summary>
        /// Updates an installer in the db
        /// </summary>
        /// <param name="installer"></param>
        /// <returns></returns>
        [HttpPut]
        [Authorize]
        public async Task<IResult> Put([FromBody] Installer installer)
        {
            try
            {
                var response = await _supabase.From<Installer>().Update(installer);
                return Results.Ok(response.Model.ToJson());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Deletes an installer from the db ***WARNING. THIS DELETES ALL INSTALLS AND PLANTS RELATED TO THIS USER***
        /// </summary>
        /// <param name="installer_id"></param>
        /// <returns></returns>
        [HttpDelete]
        [Authorize]
        public async Task<IResult> Delete(string installer_id)
        {
            try
            {
                await _supabase.From<Installer>().Where(x => x.Id == installer_id).Delete();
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