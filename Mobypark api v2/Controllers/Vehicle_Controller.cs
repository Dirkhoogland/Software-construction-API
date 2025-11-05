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
        [HttpGet("ByUserId/{user_id}")]
        public async Task<IActionResult> GetByUserId(long user_id)
        {
            Vehicle[] Vehicles = await _context.Vehicles
                .Where(V => V.UserId == user_id)
                .ToArrayAsync();

            if (Vehicles is null || Vehicles.Length == 0) return NotFound();

            return Ok(Vehicles);
        }
        [HttpGet("ByVehicleId/{id}")]
        
        public async Task<IActionResult> GetByVehicleId(long id)
        {
            Vehicle? Vehicle = await _context.Vehicles
                .Where(V => V.ID == id)
                .FirstOrDefaultAsync();

            if (Vehicle is null) return NotFound();

            return Ok(Vehicle);
        }
        [HttpPost("NEW/Vehicle")]
        // Request body example
        // {
        //     "userId": 2, 
        //     "licensePlate": "string",
        //     "make": "string",
        //     "model": "string",
        //     "color": "string",
        //     "year": 2025,
        //     "createdAt": "2025-11-03T15:25:57.206Z"
        // }
        public async Task<IActionResult> NewVechicle([FromBody] Vehicle vehicle)
        {
            try
            {
                _context.Vehicles.Add(vehicle);
                await _context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine("Error: \n" + e);
                return StatusCode(500, "Error: \n" + e);
            }

            return Ok(vehicle);
        }
        [HttpPut("EDIT/Vehicle/{user_id}")]
        public async Task<IActionResult> EditVechicle(int user_id, [FromBody] Vehicle newData)
        {
            Vehicle? vehicle = _context.Vehicles
                .Where(v => v.UserId == user_id)
                .FirstOrDefault();

            if (vehicle == null) { return NotFound("No matching vehicle found to edit"); }

            try
            {
                // Update fields
                vehicle.LicensePlate = newData.LicensePlate;
                vehicle.Make = newData.Make;
                vehicle.Model = newData.Model;
                vehicle.Color = newData.Color;
                vehicle.Year = newData.Year;
                vehicle.CreatedAt = newData.CreatedAt;

                // Save changes
                await _context.SaveChangesAsync();

            }
            catch (Exception e)
            {
                Console.WriteLine("Error: \n" + e);
                return StatusCode(500, "Error: \n" + e);
            }

            return Ok(vehicle + " => " + newData);
        }
        [HttpDelete("DELETE/Vehicle/{id}")]
        // Request body example
        // {
        //     "userId": 2,
        //     "licensePlate": "string",
        //     "make": "string",
        //     "model": "string",
        //     "color": "string",
        //     "year": 2025,
        //     "createdAt": "2025-11-03T15:25:57.206Z"
        // }
        public async Task<IActionResult> DeleteVechicle(int id)
        {
            Vehicle? vehicle = _context.Vehicles
                .Where(v => v.ID == id)
                .FirstOrDefault();

            if (vehicle == null) { return NotFound("No matching vehicle found to delete"); }

            try
            {
                // Delete matching vehicle fields
                _context.Vehicles.Remove(vehicle);

                // Save changes
                await _context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine("Error: \n" + e);
                return StatusCode(500, "Error: \n" + e);
            }

            return Ok(vehicle);
        }

        // Request body example
        // {
        //     "userId": 2,
        //     "licensePlate": "string",
        //     "make": "string",
        //     "model": "string",
        //     "color": "string",
        //     "year": 2025,
        //     "createdAt": "2025-11-03T15:25:57.206Z"
        // }
    }
}