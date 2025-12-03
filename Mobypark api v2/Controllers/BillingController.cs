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

            // 1) kijkt of de user bestaat en zo niet geeft een duidelijke error terug
            var user = await _db.Users
                                .AsNoTracking()
                                .FirstOrDefaultAsync(u => u.Username == username);

            if (user is null)
            {
                _logger.LogInformation("Billing request for non-existing user: {Username}", username);
                return NotFound(new { error = "User not found" });
            }

            // Authorization: only the user themselves or Admin/SuperAdmin
            var currentUser = await _db.Users.FirstOrDefaultAsync(u => u.Username == User!.Identity!.Name);
            if (currentUser is null) return Unauthorized();
            if (!(currentUser.Role == Role.Admin || currentUser.Role == Role.SuperAdmin) && !string.Equals(currentUser.Username, username, StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            // 2) laad alle billing records die met die usernaam zijn geassocieerd zijn. 
            var billings = await _db.BillingInformations
                                    .Include(b => b.Payment)
                                        .ThenInclude(p => p.InitiatorUser)
                                    .AsNoTracking()
                                    .Where(b => b.Payment != null && b.Payment.InitiatorId == user.ID)
                                    .ToListAsync();

            // 3) Als er geen billing records zijn, geef een duidelijke response terug
            if (billings.Count == 0)
            {
                _logger.LogInformation("No billing records found for user: {Username}", username);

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
                                .Include(b => b.Payment)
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

// Lightweight DTO for responses
public sealed class BillingInfoDto
{
    public long Id { get; init; }
    public long PaymentId { get; init; }
    public string? Transaction { get; init; }
    public decimal Amount { get; init; }
    public DateTimeOffset Date { get; init; }
    public string? Method { get; init; }
    public string? Issuer { get; init; }
    public string? Bank { get; init; }
    public int? InitiatorId { get; init; }
    public string? InitiatorUsername { get; init; }
}
