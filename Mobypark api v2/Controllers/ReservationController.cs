using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Services;
using System.Text.RegularExpressions;
using Mobypark_api_v2.Models.Enums;
// using Mobypark_api_v2.Services.Security; // For RoleHelpers
// using Mobypark_api_v2.Models.Enums; // For Role enum

namespace Mobypark_api_v2.Controllers
{
    [ApiController]
    [Authorize] // All endpoints require an authenticated session
    [Route("api/[controller]")]
    public class ReservationController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IPriceCalculator _priceCalculator;
        private readonly IDiscountService _discountService;
        // private readonly ISessionStore _sessionStore; // Needed for auth

        public ReservationController(AppDbContext context, IPriceCalculator priceCalculator, IDiscountService discountService /*, ISessionStore sessionStore*/)
        {
            _context = context;
            _priceCalculator = priceCalculator;
            _discountService = discountService;
            // _sessionStore = sessionStore;
        }

        // Helper to get current user from session token
        /*
        private User? GetCurrentUser()
        {
            if (!Request.Headers.TryGetValue("Session-Token", out var tokenValues))
                return null;
            
            var token = tokenValues.FirstOrDefault();
            if (string.IsNullOrEmpty(token))
                return null;

            var session = _sessionStore.GetSession(token);
            if (session == null || session.IsExpired)
                return null;

            // In a real app, you might load the full user from DB if needed, 
            // but the session usually has basic info like ID and Role.
            // Here we assume we can get the user ID from the session.
            // For this example, let's assume we fetch the user from DB to be safe.
            
            // Note: This is synchronous for simplicity in this helper, 
            // but ideally you'd use async/await in the controller methods.
            return _context.Users.Find(session.UserId);
        }
        */

        private static bool IsAdmin(Mobypark_api_v2.Models.Enums.Role role) => role == Mobypark_api_v2.Models.Enums.Role.Admin || role == Mobypark_api_v2.Models.Enums.Role.SuperAdmin;

        private async Task<User?> GetCurrentUserAsync()
        {
            var username = User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username)) return null;
            return await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetReservationById(int id)
        {
            /*
            var currentUser = GetCurrentUser();
            if (currentUser == null) return Unauthorized(new { error = "Invalid or missing session token" });
            */

            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null) return Unauthorized();

            var reservation = await _context.Reservations
                                            .Include(r => r.User)
                                            .Include(r => r.ParkingLot)
                                            .FirstOrDefaultAsync(r => r.ID == id);

            if (reservation == null)
            {
                return NotFound(new { error = "Reservation not found" });
            }

            /*
            // Authorization: Only Admin/SuperAdmin or the owner can view
            if (!RoleHelpers.IsAdmin(currentUser.Role) && !RoleHelpers.IsSuperAdmin(currentUser.Role) && reservation.UserId != currentUser.ID)
            {
                return Forbid();
            }
            */

            var Res_dto = new ReservationDTO
            {
                ID = reservation.ID,
                UserId = reservation.UserId,
                Username = reservation.User?.Username,
                ParkingLotId = reservation.ParkingLotId,
                ParkingLotName = reservation.ParkingLot?.Name,
                StartTime = reservation.StartTime,
                EndTime = reservation.EndTime,
                Status = reservation.Status,
                CreatedAt = reservation.CreatedAt,
                Cost = reservation.Cost,
                OriginalCost = reservation.OriginalCost,
                DiscountCode = reservation.DiscountCode?.Code,
                DiscountAmount = reservation.DiscountAmount
            };

            return Ok(Res_dto);
        }

        [HttpGet("ReservationsByUserId/{userId:int}")]
        public async Task<IActionResult> GetReservationsByUserId(int userId)
        {
            /*
            var currentUser = GetCurrentUser();
            if (currentUser == null) return Unauthorized(new { error = "Invalid or missing session token" });

            // Authorization: Only Admin/SuperAdmin or the user themselves can view their reservations
            if (!RoleHelpers.IsAdmin(currentUser.Role) && !RoleHelpers.IsSuperAdmin(currentUser.Role) && currentUser.ID != userId)
            {
                return Forbid();
            }
            */

            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null) return Unauthorized();

            // Only admins or the user themselves can list
            if (!IsAdmin(currentUser.Role) && currentUser.ID != userId) return Forbid();

            User? user = await _context.Users.FindAsync(userId);
            if (user == null) { return NotFound($"User with ID: {userId} does not exist."); }

            var Reservations = await _context.Reservations
                .Where(u => u.UserId == userId)
                .ToListAsync();

            if (Reservations is null || Reservations.Count == 0) return NotFound("No reservations registered or found");
            var dtos = Reservations.Select(reservation => new ReservationDTO
            {
                ID = reservation.ID,
                UserId = reservation.UserId,
                Username = reservation.User?.Username,
                ParkingLotId = reservation.ParkingLotId,
                ParkingLotName = reservation.ParkingLot?.Name,
                StartTime = reservation.StartTime,
                EndTime = reservation.EndTime,
                Status = reservation.Status,
                CreatedAt = reservation.CreatedAt,
                Cost = reservation.Cost,
                OriginalCost = reservation.OriginalCost,
                DiscountCode = reservation.DiscountCode?.Code,
                DiscountAmount = reservation.DiscountAmount
            }).ToList();
            return Ok(dtos);
        }

        [HttpPost]
        public async Task<IActionResult> Post([FromBody] ReservationCreateDTO dto)
        {
            /*
            var currentUser = GetCurrentUser();
            if (currentUser == null) return Unauthorized(new { error = "Invalid or missing session token" });

            // Authorization: Users can only create reservations for themselves unless they are Admin/SuperAdmin
            if (!RoleHelpers.IsAdmin(currentUser.Role) && !RoleHelpers.IsSuperAdmin(currentUser.Role) && currentUser.ID != dto.UserId)
            {
                return Forbid();
            }
            */

            if (!ModelState.IsValid) return BadRequest(ModelState);

            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null) return Unauthorized();

            // Non-admins can only create for themselves
            if (!IsAdmin(currentUser.Role) && currentUser.ID != dto.UserId) return Forbid();

            var user = await _context.Users.FindAsync(dto.UserId);
            if (user is null) return BadRequest(new { error = "User not found" });

            var parkingLot = await _context.ParkingLots.FindAsync(dto.ParkingLotId);
            if (parkingLot is null) return BadRequest(new { error = "Parking-Lot not found" });

            //Reject reservation if a duplicate reservation exist with same user and park

            var costResult = _priceCalculator.Calculate(parkingLot, dto.StartTime.UtcDateTime, dto.EndTime.UtcDateTime);

            var reservation = new Reservation
            {
                //Id handled by EF
                UserId = dto.UserId,
                User = user,
                ParkingLotId = dto.ParkingLotId,
                ParkingLot = parkingLot,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                OriginalCost = costResult.Amount,
                Cost = costResult.Amount,
                DiscountAmount = 0m
            };

            _context.Reservations.Add(reservation);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(dto.DiscountCode))
            {
                try
                {
                    await _discountService.ApplyToReservationAsync(reservation, dto.DiscountCode!, dto.UserId);
                }
                catch (Exception e)
                {
                    return UnprocessableEntity(new { error = e.Message });
                }
            }

            return CreatedAtAction(nameof(GetReservationById), new { id = reservation.ID }, reservation);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] ReservationCreateDTO dto)
        {
            /*
            var currentUser = GetCurrentUser();
            if (currentUser == null) return Unauthorized(new { error = "Invalid or missing session token" });
            */

            if (!ModelState.IsValid) return BadRequest(ModelState);

            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null) return Unauthorized();

            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation == null)
            {
                return NotFound(new { error = "Reservation not found" });
            }

            /*
            // Authorization: Only Admin/SuperAdmin or the owner can update
            if (!RoleHelpers.IsAdmin(currentUser.Role) && !RoleHelpers.IsSuperAdmin(currentUser.Role) && reservation.UserId != currentUser.ID)
            {
                return Forbid();
            }

            // Prevent users from reassigning reservation to another user unless Admin
            if (dto.UserId != reservation.UserId && !RoleHelpers.IsAdmin(currentUser.Role) && !RoleHelpers.IsSuperAdmin(currentUser.Role))
            {
                 return Forbid();
            }
            */

            // Authorization: only admin/superadmin or owner
            if (!IsAdmin(currentUser.Role) && reservation.UserId != currentUser.ID) return Forbid();

            // Prevent user reassignment unless admin
            if (dto.UserId != reservation.UserId && !IsAdmin(currentUser.Role)) return Forbid();

            // Update fields
            reservation.StartTime = dto.StartTime;
            reservation.EndTime = dto.EndTime;

            // Handle ParkingLot change
            if (reservation.ParkingLotId != dto.ParkingLotId)
            {
                var parkingLot = await _context.ParkingLots.FindAsync(dto.ParkingLotId);
                if (parkingLot is null) return BadRequest(new { error = "Parking-Lot not found" });
                reservation.ParkingLotId = dto.ParkingLotId;
                reservation.ParkingLot = parkingLot;
            }

            // Handle User change
            if (reservation.UserId != dto.UserId)
            {
                var user = await _context.Users.FindAsync(dto.UserId);
                if (user is null) return BadRequest(new { error = "User not found" });
                reservation.UserId = dto.UserId;
                reservation.User = user;
            }

            // Recalculate base cost for updated time/location
            var lotForPricing = reservation.ParkingLot ?? await _context.ParkingLots.FindAsync(reservation.ParkingLotId);
            if (lotForPricing is null) return BadRequest(new { error = "Parking-Lot not found" });

            var baseCost = _priceCalculator.Calculate(lotForPricing, reservation.StartTime.UtcDateTime, reservation.EndTime.UtcDateTime);
            reservation.OriginalCost = baseCost.Amount;
            reservation.Cost = baseCost.Amount;
            reservation.DiscountAmount = 0m;

            // If a discount was applied before, re-validate and re-apply it for the updated reservation (incl user changes)
            string? discountCodeValue = null;
            if (reservation.DiscountCodeId.HasValue)
            {
                discountCodeValue = await _context.DiscountCodes.AsNoTracking()
                    .Where(d => d.Id == reservation.DiscountCodeId.Value)
                    .Select(d => d.Code)
                    .FirstOrDefaultAsync();

                if (!string.IsNullOrWhiteSpace(discountCodeValue))
                {
                    try
                    {
                        await _discountService.ApplyToReservationAsync(reservation, discountCodeValue, reservation.UserId);
                    }
                    catch (Exception e)
                    {
                        return UnprocessableEntity(new { error = e.Message });
                    }
                }
            }

            _context.Entry(reservation).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            // Return the updated reservation DTO
            var updatedDto = new ReservationDTO
            {
                ID = reservation.ID,
                UserId = reservation.UserId,
                Username = reservation.User?.Username ?? await _context.Users.AsNoTracking().Where(u => u.ID == reservation.UserId).Select(u => u.Username).FirstOrDefaultAsync(),
                ParkingLotId = reservation.ParkingLotId,
                ParkingLotName = reservation.ParkingLot?.Name ?? lotForPricing.Name,
                StartTime = reservation.StartTime,
                EndTime = reservation.EndTime,
                Status = reservation.Status,
                CreatedAt = reservation.CreatedAt,
                Cost = reservation.Cost,
                OriginalCost = reservation.OriginalCost,
                DiscountCode = discountCodeValue,
                DiscountAmount = reservation.DiscountAmount
            };

            return Ok(updatedDto);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            /*
            var currentUser = GetCurrentUser();
            if (currentUser == null) return Unauthorized(new { error = "Invalid or missing session token" });
            */

            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null) return Unauthorized();

            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation == null)
            {
                return NotFound(new { error = "Reservation not found" });
            }

            /*
            // Authorization: Only Admin/SuperAdmin or the owner can delete
            if (!RoleHelpers.IsAdmin(currentUser.Role) && !RoleHelpers.IsSuperAdmin(currentUser.Role) && reservation.UserId != currentUser.ID)
            {
                return Forbid();
            }
            */

            // Authorization: only admin/superadmin or owner
            if (!IsAdmin(currentUser.Role) && reservation.UserId != currentUser.ID) return Forbid();

            _context.Reservations.Remove(reservation);
            await _context.SaveChangesAsync();

            return Ok();
        }



    }
}