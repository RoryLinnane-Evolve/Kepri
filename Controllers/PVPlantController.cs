using System.Net.WebSockets;
using System.Security.Claims;
using System.Threading.Tasks;
using KepriAPI.Models.Tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

//using Microsoft.AspNetCore.Mvc;
using Supabase;

namespace KepriAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PVPlantController : ControllerBase
    {
        private readonly Client _supabase;

        public PVPlantController(Client supabase)
        {
            _supabase = supabase;
        }

        [HttpGet]
        [Authorize]
        public async Task<IResult> Get(int plant_id)
        {
            var response = await _supabase.From<PVPlant>().Where(x => x.Id == plant_id).Get();
            var plant = response.Models.FirstOrDefault();
            if (plant is null)
            {
                return Results.NotFound();
            }


            var plantResponse = new PVPlantResponse()
            {
                Id = plant.Id,
                PlantCodes = plant.PlantCodes,
                UserId = plant.UserId,
                Latitude = plant.Latitude,
                Longitude = plant.Longitude,
                IpAddress = plant.IpAddress,
                SolcastApiKey = plant.SolcastApiKey,
                SolcastResourceId = plant.SolcastResourceId,
                CreatedAt = plant.CreatedAt
            };

            return Results.Ok(plantResponse);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Post([FromBody] PVPlant plant)
        {
            // Set the UserId to the authenticated user's ID
            plant.UserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            var response = await _supabase.From<PVPlant>().Insert(plant);
            return Ok(response.Models.First().Id);
        }
    }
}