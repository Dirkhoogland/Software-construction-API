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
        public async Task<IActionResult> Get(long id)
        {
            var Vehicles = await _context.Vehicles
                .Where(V => V.UserId == id)
                .ToListAsync();

            if (Vehicles is null || Vehicles.Count == 0) return NotFound();


            return Ok(Vehicles);
        }
    }
}
