using Kepri.Domain.DBModels;
using Kepri.Infrastructure.DB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NuGet.Protocol;
using Supabase;

namespace Kepri.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InstallerController(ILogger<InstallerController> logger, KepriDBContext dbContext)
        : ControllerBase {
        /// <summary>
        /// Gets an installer by the installer's ID
        /// </summary>
        /// <param name="installer_id"></param>
        /// <returns></returns>
        [HttpGet]
        [Authorize]
        public async Task<IResult> Get(string installer_id)
        {
            try {
                var result = dbContext.Roles.Where(x => x.Id == 1).Select(x => x.Name).ToList();
                var installer = await dbContext.Installers.FirstOrDefaultAsync(i => i.Id == new Guid(installer_id));
                if (installer == null)
                {
                    return Results.NotFound("Installer not found.");
                }
                return Results.Ok(installer);
            }
            catch (Exception ex)
            {
                logger.LogError(ex.Message);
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
        public async Task<IResult> GetAll()
        {
            try
            {
                var installers = await dbContext.Installers.ToListAsync();
                return Results.Ok(installers);
            }
            catch (Exception ex)
            {
                logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Inserts a new installer
        /// </summary>
        /// <param name="new_installer"></param>
        /// <returns></returns>
        [HttpPost]
        [Authorize]
        public async Task<IResult> Post([FromBody] Installer new_installer)
        {
            try
            {
                await dbContext.Installers.AddAsync(new_installer);
                await dbContext.SaveChangesAsync();
                return Results.Ok(new_installer);
            }
            catch (Exception ex)
            {
                logger.LogError(ex.Message);
                return Results.BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Updates an installer in the database
        /// </summary>
        /// <param name="installer"></param>
        /// <returns></returns>
        [HttpPut]
        [Authorize]
        public async Task<IResult> Put([FromBody] Installer installer)
        {
            try
            {
                dbContext.Installers.Update(installer);
                await dbContext.SaveChangesAsync();
                return Results.Ok(installer);
            }
            catch (Exception ex)
            {
                logger.LogError(ex.Message);
                return Results.Problem(ex.Message);
            }
        }

        /// <summary>
        /// Deletes an installer from the database
        /// </summary>
        /// <param name="installer_id"></param>
        /// <returns></returns>
        [HttpDelete]
        [Authorize]
        public async Task<IResult> Delete(string installer_id)
        {
            try
            {
                var installer = await dbContext.Installers.FirstOrDefaultAsync(i => i.Id == new Guid(installer_id));
                if (installer == null)
                {
                    return Results.NotFound("Installer not found.");
                }

                dbContext.Installers.Remove(installer);
                await dbContext.SaveChangesAsync();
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