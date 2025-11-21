using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Mobypark_api_v2.Data;
using System.Text.RegularExpressions;

namespace Mobypark_api_v2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReservationController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReservationController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetReservationById(int id)
        {
            var reservation = await _context.Reservations
                                            .Include(r => r.User)
                                            .Include(r => r.ParkingLot)
                                            .FirstOrDefaultAsync(r => r.ID == id);

            if (reservation == null)
            {
                return NotFound(new { error = "Reservation not found" });
            }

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
                Cost = reservation.Cost
            };

            return Ok(Res_dto);
        }

        [HttpGet("user/{userId:int}")]

    }
}