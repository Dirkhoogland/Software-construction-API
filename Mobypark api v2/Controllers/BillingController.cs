using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Mobypark_api_v2.Models;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using Mobypark_api_v2.Models.Enums;

namespace Mobypark_api_v2.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class BillingController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly ILogger<BillingController> _logger;

        public BillingController(AppDbContext db, ILogger<BillingController> logger)
        {
            _db = db;
            _logger = logger;
        }

        // GET api/billing/user/{username}
        // haalt alle billing informatie met de betreffende username op
        [HttpGet("user/{username}")]
        public async Task<IActionResult> GetByUsername(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return BadRequest(new { error = "Username is required" });

            // This endpoint now returns billing information for the currently logged-in user.
            // The {username} path segment is retained for backward compatibility, but must match.
            var currentUsername = User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(currentUsername)) return Unauthorized();

            var currentUser = await _db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Username == currentUsername);

            if (currentUser is null) return Unauthorized();
            if (!string.Equals(currentUser.Username, username, StringComparison.OrdinalIgnoreCase))
                return Forbid();

            // 2) laad alle billing records die met die usernaam zijn geassocieerd zijn. 
            var billings = await _db.BillingInformations
                                    .Include(b => b.Payment!)
                                        .ThenInclude(p => p.InitiatorUser)
                                    .AsNoTracking()
                                    .Where(b => b.Payment != null && b.Payment.InitiatorId == currentUser.ID)
                                    .ToListAsync();

            // 3) Als er geen billing records zijn, geef een duidelijke response terug
            if (billings.Count == 0)
            {
                _logger.LogInformation("No billing records found for user: {Username}", currentUser.Username);

                // returned een 200 met een melding dat er geen billing records zijn
                return Ok(new List<BillingInfoDto>());
            }

            var dtos = billings.Select(billing => new BillingInfoDto
            {
                Id = billing.Id,
                PaymentId = billing.PaymentId,
                Transaction = billing.Payment?.Transaction,
                Amount = billing.Amount,
                Date = billing.Date,
                Method = billing.Method,
                Issuer = billing.Issuer,
                Bank = billing.Bank,
                InitiatorId = billing.Payment?.InitiatorId,
                InitiatorUsername = billing.Payment?.InitiatorUser?.Username
            }).ToList();

            return Ok(dtos);
        }

        // GET api/billing
        // Returns all billing information (no paging)
        [HttpGet]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> GetAll()
        {
            var items = await _db.BillingInformations
                                .Include(b => b.Payment!)
                                    .ThenInclude(p => p.InitiatorUser)
                                .AsNoTracking()
                                .OrderBy(b => b.Id)
                                .Select(billing => new BillingInfoDto
                                {
                                    Id = billing.Id,
                                    PaymentId = billing.PaymentId,
                                    Transaction = billing.Payment!.Transaction,
                                    Amount = billing.Amount,
                                    Date = billing.Date,
                                    Method = billing.Method,
                                    Issuer = billing.Issuer,
                                    Bank = billing.Bank,
                                    InitiatorId = billing.Payment!.InitiatorId,
                                    InitiatorUsername = billing.Payment!.InitiatorUser!.Username
                                })
                                .ToListAsync();

            return Ok(items);
        }
    }
}

