using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Mobypark_api_v2.Data;

namespace Mobypark_api_v2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VehicleController : ControllerBase
    {
        private readonly AppDbContext _context;

        public VehicleController(AppDbContext context)
        {
            _context = context;
        }
        [HttpGet("id:int")]
        public async Task<IActionResult> GetById(long id)
        {
            var Vehicles = await _context.Vehicles
                .Where(V => V.UserId == id)
                .ToListAsync();

            if (Vehicles is null || Vehicles.Count == 0) return NotFound();


            return Ok(Vehicles);
        }
        [HttpPost("NEW/Vehicle")]
        // Request body example
        // {
        //     "licensePlate": "string",
        //     "make": "string",
        //     "model": "string",
        //     "color": "string",
        //     "year": 2025,
        //     "createdAt": "2025-11-03T15:25:57.206Z"
        // }
        public async Task<IActionResult> NewVechicle([FromBody] Vehicle vehicle)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            // make sure the initiator exists (do not accept a full User payload)
            var user = await _context.Users.FindAsync(vehicle.UserId);
            if (user is null) return BadRequest(new { error = "Initiator user not found" });


            try
            {
                _context.Vehicles.Add(vehicle);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                if (ex.InnerException != null)
                {
                    return Conflict(new { error = "Database update error", detail = ex.InnerException.Message });
                }
                return Conflict(new { error = "Database update error" });
            }

            return Ok(vehicle);
        }
    }
}
