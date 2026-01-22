using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models.Enums;
using Mobypark_api_v2.Services;
using Microsoft.EntityFrameworkCore.Storage;

namespace Mobypark_api_v2.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class PaymentsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IDiscountService _discountService;

        public PaymentsController(AppDbContext db, IDiscountService discountService)
        {
            _db = db;
            _discountService = discountService;
        }

        // GET api/payments/{id}  geeft het laatste payment terug met payment id
        [HttpGet("{id:long}")]
        public async Task<IActionResult> Get(long id)
        {
            var username = User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username)) return Unauthorized();
            var payment = await _db.Payments
                                   .Include(p => p.InitiatorUser)
                                   .FirstOrDefaultAsync(p => p.Id == id);

            if (payment is null) return NotFound();

            var dto = new PaymentDto
            {
                Id = payment.Id,
                Transaction = payment.Transaction,
                Amount = payment.Amount,
                InitiatorId = payment.InitiatorId,
                ReservationId = payment.ReservationId,
                InitiatorUsername = payment.InitiatorUser?.Username,
                CreatedAt = payment.CreatedAt,
                Completed = payment.Completed,
                Hash = payment.Hash
            };

            return Ok(dto);
        }

        // GET api/payments/initiator/{initiatorId} -> returns list of PaymentDto
        [HttpGet("initiator/{initiatorId:int}")]
        public async Task<IActionResult> GetByInitiatorId(int initiatorId)
        {
            var currentUser = await _db.Users.FirstOrDefaultAsync(u => u.Username == User!.Identity!.Name);
            if (currentUser is null) return Unauthorized();
            // Only admin or same user id
            if (!(currentUser.Role == Role.Admin || currentUser.Role == Role.SuperAdmin) && currentUser.ID != initiatorId)
                return Forbid();
            var payments = await _db.Payments
                                   .Where(p => p.InitiatorId == initiatorId)
                                   .Include(p => p.InitiatorUser)
                                   .ToListAsync();

            if (payments.Count == 0) return NotFound();

            var dtos = payments.Select(payment => new PaymentDto
            {
                Id = payment.Id,
                Transaction = payment.Transaction,
                Amount = payment.Amount,
                InitiatorId = payment.InitiatorId,
                ReservationId = payment.ReservationId,
                InitiatorUsername = payment.InitiatorUser?.Username,
                CreatedAt = payment.CreatedAt,
                Completed = payment.Completed,
                Hash = payment.Hash
            }).ToList();

            return Ok(dtos);
        }

        // voorbeeld payload
        //"transaction": "tx-12345",
        //"amount": 19.95,
        //"initiatorId": 1,
        //"createdAt": "2025-10-17T12:00:00Z",
        //"completed": true,
        //"hash": "sha256:abcd-1234ef..."


        // POST api/payments
        // Accepts PaymentCreateDto (alleen payment data + InitiatorId)
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] PaymentCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var currentUser = await _db.Users.FirstOrDefaultAsync(u => u.Username == User!.Identity!.Name);
            if (currentUser is null) return Unauthorized();
            var isAdmin = currentUser.Role == Role.Admin || currentUser.Role == Role.SuperAdmin;
            var initiatorId = dto.InitiatorId ?? currentUser.ID;

            // Non-admins can only create payments for themselves
            if (!isAdmin && currentUser.ID != initiatorId)
                return Forbid();

            // make sure the initiator exists (do not accept a full User payload)
            var user = await _db.Users.FindAsync(initiatorId);
            if (user is null) return BadRequest(new { error = "Initiator user not found" });

            // make sure the reservation exists ssss
            var reservation = await _db.Reservations.FindAsync(dto.ReservationId);
            if (reservation is null) return BadRequest(new { error = "Reservation not found" });

            // Non-admins can only pay for their own reservation
            if (!isAdmin && reservation.UserId != currentUser.ID)
                return Forbid();

            // Basic tamper check: amount must match the reservation cost (after discount)
            if (dto.Amount != reservation.Cost)
                return UnprocessableEntity(new { error = "Payment amount must match reservation cost" });

            // optional: reject duplicate transaction early
            if (await _db.Payments.AnyAsync(p => p.Transaction == dto.Transaction))
                return Conflict(new { error = "Transaction already exists" });

            // Use an explicit transaction when supported (e.g. SQLite), but avoid the EF InMemory
            // provider which doesn't support transactions and can fail tests when warnings are treated as errors.
            IDbContextTransaction? tx = null;
            if (!_db.Database.IsInMemory())
            {
                tx = await _db.Database.BeginTransactionAsync();
            }

            var payment = new Payment
            {
                // Id left as default so EF will assign it
                Transaction = dto.Transaction,
                Amount = dto.Amount,
                InitiatorId = initiatorId,
                ReservationId = dto.ReservationId,
                // set CreatedAt server-side (not client-controlled)
                CreatedAt = DateTimeOffset.UtcNow,
                Completed = dto.Completed ?? false,
                Hash = dto.Hash
            };

            _db.Payments.Add(payment);
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                if (tx is not null) await tx.RollbackAsync();
                if (ex.InnerException != null)
                {
                    return Conflict(new { error = "Database update error", detail = ex.InnerException.Message });
                }
                return Conflict(new { error = "Database update error" });
            }

            // Create billing record when payment is completed.
            // BillingInformation holds receipt-like details (method/issuer/bank are optional).
            if (payment.Completed)
            {
                var billingExists = await _db.BillingInformations
                    .AsNoTracking()
                    .AnyAsync(b => b.PaymentId == payment.Id);

                if (!billingExists)
                {
                    _db.BillingInformations.Add(new BillingInformation
                    {
                        PaymentId = payment.Id,
                        Amount = payment.Amount,
                        Date = payment.CreatedAt,
                        Method = null,
                        Issuer = null,
                        Bank = null
                    });

                    await _db.SaveChangesAsync();
                }

                // Confirm reserved discount usage once payment is completed
                await _discountService.ConfirmReservationDiscountAsync(payment.ReservationId);
            }

            if (tx is not null) await tx.CommitAsync();

            var resultDto = new PaymentPostDto
            {
                Id = payment.Id,
                Transaction = payment.Transaction,
                Amount = payment.Amount,
                OriginalCost = reservation.OriginalCost,
                DiscountAmount = reservation.DiscountAmount,
                FinalAmount = reservation.Cost,
                InitiatorId = payment.InitiatorId,
                ReservationId = payment.ReservationId,
                InitiatorUsername = user.Username,
                Completed = payment.Completed,
                Hash = payment.Hash
            };

            return Ok(resultDto);

        }
        [HttpGet("Refund/{transaction}")]
        public async Task<IActionResult> GetRefund(string transaction)
        {
            if (string.IsNullOrWhiteSpace(transaction)) return BadRequest("Transaction is required");
            Payment? payment = _db.Payments.FirstOrDefault(p => p.Transaction == transaction);

            if (payment == null) { return NotFound("Payment not found"); }

            Refund? refund = await _db.Refunds
                .Include(r => r.Payment)
                .FirstOrDefaultAsync(r => r.Payment == payment);

            if (refund == null) { return NotFound("No refund for payment found"); }
            return Ok(refund);
        }
        [HttpPost("Refund/{transaction}")]
        public async Task<IActionResult> GiveRefund(string transaction)
        {
            if (string.IsNullOrWhiteSpace(transaction)) return BadRequest("Transaction is required");
            Payment? payment = _db.Payments.FirstOrDefault(p => p.Transaction == transaction);

            if (payment == null) { return NotFound("Payment not found"); }

            Reservation? reservation = _db.Reservations.FirstOrDefault(r => r.ID == payment.ReservationId);

            if (reservation == null) { return NotFound("Reservation of Payment not found, refund could not be validated"); }

            DateTime currentTime = DateTime.Now;
            DateTime ValidDate = currentTime.AddHours(24);
            string subString = $"User has already cancelled the reservation.\n\nReservation:\n\n{reservation}";
            if (reservation.StartTime < ValidDate) { return UnprocessableEntity($"A refund can only be requested up to 24 hours before the reservation starts."); }
            if (reservation.Status == Status.Cancelled) { return Conflict($"{subString}"); }
            if (reservation.Status == Status.CancelledAndRefunded)
            {
                Refund? readRefund = _db.Refunds
                    .Include(r => r.Payment)
                    .FirstOrDefault(r => r.Payment == payment);

                if (readRefund == null) { return Conflict($"{subString}\n\nPayment:\n\nError:\ncould not retrieve refund info.\nAcording to Reservation status user should have received one."); }
                return Conflict($"{subString}\n\nPayment:\n\n{readRefund}");
            }
            Status fallback = reservation.Status; // fallback incase refund fails
            fallback = (Status)(int)fallback; // prefents refrence binding, 
            try
            {

                if (payment.Completed == true)
                {
                    Refund refund = new Refund()
                    {
                        Payment = payment,
                        RefundCreatedAt = DateTimeOffset.UtcNow,
                    };
                    reservation.Status = Status.CancelledAndRefunded;
                    _db.Refunds.Add(refund);
                    await _db.SaveChangesAsync();
                    return Ok($"Reservation from User {reservation.UserId} cancelled and refunded\n\nRefund:\n\n" + refund);
                }
                reservation.Status = Status.Cancelled;
                await _db.SaveChangesAsync();
                return Ok($"Reservation from User {reservation.UserId} cancelled");
            }
            catch (Exception e)
            {
                reservation.Status = fallback;
                return StatusCode(500, "An unexpected error occurred while processing the refund");
            }
        }
    }
}