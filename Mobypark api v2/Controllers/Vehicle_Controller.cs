using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Mobypark_api_v2.Data;
using System.Text.RegularExpressions;
using Mobypark_api_v2.Models.Enums;

namespace Mobypark_api_v2.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class VehicleController : ControllerBase
    {
        private readonly AppDbContext _context;
        public VehicleController(AppDbContext context)
        {
            _context = context;
        }
        private bool IsValidPlate(string licensePlate)
        {
            // All NL licenceplate formats
            licensePlate = licensePlate.ToUpper();
            string[] forbiden_frag = { "0", "00", "000" }; // forbiden to have all 0's in licence plate frag
            Regex IsValid = new Regex(
                @"^(?:[A-Z]{2}-\d{2}-\d{2}|\d{2}-\d{2}-[A-Z]{2}|\d{2}-[A-Z]{2}-\d{2}|[A-Z]{2}-\d{2}-[A-Z]{2}|[A-Z]{2}-[A-Z]{2}-\d{2}|\d{2}-[A-Z]{2}-[A-Z]{2}|[A-Z]{2}-\d{3}-[A-Z]|\d-\d{3}-[A-Z]{2}|[A-Z]{3}-\d{2}-[A-Z]|\d-\d{2}-[A-Z]{3})|[A-Z]-\d{3}-[A-Z]{2}$"
            );
            string[] frags = licensePlate.Split('-');
            if (frags.Length != 3 ||
                    forbiden_frag.Contains(frags[0]) ||
                    forbiden_frag.Contains(frags[1]) ||
                    forbiden_frag.Contains(frags[2]) ||
                    frags.Any(f => f.Contains('Q')) // No Q's in dutch licensePltes allowed appearently
                )
            { return false; }
            return IsValid.IsMatch(licensePlate);
        }
        [HttpGet("ByUserId/{user_id}")]
        public async Task<IActionResult> GetByUserId(int user_id)
        {
            var currentUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == User!.Identity!.Name);
            if (currentUser is null) return Unauthorized();
            if (!(currentUser.Role == Role.Admin || currentUser.Role == Role.SuperAdmin) && currentUser.ID != user_id)
                return Forbid();
            User? user = await _context.Users
                .FindAsync(user_id);

            if (user == null) { return NotFound($"User with ID: {user_id} does not exist"); }

            Vehicle[] Vehicles = await _context.Vehicles
                .Where(V => V.UserId == user_id)
                .ToArrayAsync();

            if (Vehicles is null || Vehicles.Length == 0) return NotFound("No vehicle registered");

            return Ok(Vehicles);
        }
        [HttpGet("ByVehicleId/{id}")]
        public async Task<IActionResult> GetByVehicleId(long id)
        {
            var currentUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == User!.Identity!.Name);
            if (currentUser is null) return Unauthorized();
            Vehicle? Vehicle = await _context.Vehicles
                .Where(V => V.ID == id)
                .FirstOrDefaultAsync();

            if (Vehicle is null) return NotFound($"No vehicle with id {id} found");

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
        public async Task<IActionResult> NewVehicle([FromBody] NewVehicleDTO vehicle)
        {
            if (vehicle is null) return BadRequest("No payload supplied");
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var currentUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == User!.Identity!.Name);
            if (currentUser is null) return Unauthorized();
            if (!(currentUser.Role == Role.Admin || currentUser.Role == Role.SuperAdmin) && currentUser.ID != vehicle.UserId)
                return Forbid();
            string[] format_displays =
            {
                "XX-99-99", "99-99-XX", "XX-99-99",
                "XX-99-XX", "XX-XX-99", "99-XX-XX",
                "XX-999-X", "X-999-XX", "XX-999-X",
                "X-999-XX", "XXX-99-X", "X-99-XXX",
                "No Q and 0 only between spaces allowed"
            };

            Vehicle newVehicle;
            User? user = _context.Users.Find(vehicle.UserId);
            bool _IsValidPlate = IsValidPlate(vehicle.LicensePlate);

            if (user == null && !_IsValidPlate) { return BadRequest($"User with ID: {vehicle.UserId} does not exist \n&&\nNot a valid License Plate format.\nValid formats: \n{string.Join(", \n", format_displays)}"); }

            if (user == null) { return NotFound($"User with ID: {vehicle.UserId} does not exist"); }

            if (!_IsValidPlate)
            {
                return BadRequest($"Not a valid License Plate format.\nValid formats: \n{string.Join(", \n", format_displays)}");
            }

            try
            {
                newVehicle = new Vehicle()
                {
                    UserId = vehicle.UserId,
                    User = user,
                    LicensePlate = vehicle.LicensePlate,
                    Make = vehicle.Make,
                    Model = vehicle.Model,
                    Color = vehicle.Color,
                    Year = vehicle.Year
                };
                _context.Vehicles.Add(newVehicle);
                await _context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine("Error: \n" + e);
                return StatusCode(500, "Error: \n" + e);
            }

            return StatusCode(201, newVehicle);
        }
        [HttpPut("EDIT/Vehicle")]
        public async Task<IActionResult> EditVehicle([FromBody] VehicleEditDTO newData)
        {
            if (newData is null) return BadRequest("No payload supplied");
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var currentUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == User!.Identity!.Name);
            if (currentUser is null) return Unauthorized();
            string[] format_displays =
            {
                "XX-99-99", "99-99-XX", "XX-99-99",
                "XX-99-XX", "XX-XX-99", "99-XX-XX",
                "XX-999-X", "X-999-XX", "XX-999-X",
                "X-999-XX", "XXX-99-X", "X-99-XXX",
                "No Q and 0 only between spaces allowed"
            };

            if (!IsValidPlate(newData.LicensePlate))
            {
                return BadRequest($"Not a valid License Plate format.\nValid formats: \n{string.Join(", \n", format_displays)}");
            }

            if (newData.ID <= 0) return BadRequest("Vehicle ID must be greater than zero");
            User? user = _context.Users.Find(newData.UserId);

            if (user == null) { return NotFound($"No User found with ID {newData.UserId}"); }

            Vehicle? vehicle = _context.Vehicles
                .Where(v => v.UserId == newData.UserId && v.ID == newData.ID)
                .FirstOrDefault();
            if (vehicle == null)
            {
                return NotFound($"No matching vehicle found with ID {newData.ID} found at user of {user.ID}.\ncheck if its the right owner.");
            }

            if (!(currentUser.Role == Role.Admin || currentUser.Role == Role.SuperAdmin) && vehicle.UserId != currentUser.ID)
            {
                return Forbid();
            }

            var oldVehicle = new VehicleEditDTO
            {
                ID = vehicle.ID,
                UserId = vehicle.UserId,
                LicensePlate = vehicle.LicensePlate,
                Make = vehicle.Make,
                Model = vehicle.Model,
                Color = vehicle.Color,
                Year = vehicle.Year
            };
            // for message display

            try
            {
                // Update fields
                vehicle.LicensePlate = newData.LicensePlate;
                vehicle.Make = newData.Make;
                vehicle.Model = newData.Model;
                vehicle.Color = newData.Color;
                vehicle.Year = newData.Year;

                // Save changes
                await _context.SaveChangesAsync();

            }

            catch (Exception e)
            {
                Console.WriteLine("Error: \n" + e);
                return StatusCode(500, "Error: \n" + e);
            }

            var NewVehicle = new VehicleEditDTO
            {
                ID = vehicle.ID,
                UserId = vehicle.UserId,
                LicensePlate = vehicle.LicensePlate,
                Make = vehicle.Make,
                Model = vehicle.Model,
                Color = vehicle.Color,
                Year = vehicle.Year
            };

            return Ok("EDIT Succes\n" + oldVehicle + "\n ↓ \n" + newData);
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
        public async Task<IActionResult> DeleteVehicle(int id)
        {
            var currentUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == User!.Identity!.Name);
            if (currentUser is null) return Unauthorized();
            Vehicle? vehicle = _context.Vehicles
                .Where(v => v.ID == id)
                .FirstOrDefault();
            if (vehicle == null) { return NotFound("No matching vehicle found to delete"); }

            if (!(currentUser.Role == Role.Admin || currentUser.Role == Role.SuperAdmin) && vehicle.UserId != currentUser.ID)
            {
                return Forbid();
            }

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

            return Ok($"DELETE Succes:\n{vehicle}");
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