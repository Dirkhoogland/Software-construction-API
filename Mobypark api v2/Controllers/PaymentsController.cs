using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Collections.Generic;
using Mobypark_api_v2.Data;


namespace Mobypark_api_v2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public PaymentsController(AppDbContext db)
        {
            _db = db;
        }

        // GET api/payments/{id}  geeft het laatste payment terug met payment id
        [HttpGet("{id:long}")]
        public async Task<IActionResult> Get(long id)
        {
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
        //"hash": "sha256:abcd1234ef..."


        // POST api/payments
        // Accepts PaymentCreateDto (alleen payment data + InitiatorId)
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] PaymentCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            // make sure the initiator exists (do not accept a full User payload)
            var user = await _db.Users.FindAsync(dto.InitiatorId);
            if (user is null) return BadRequest(new { error = "Initiator user not found" });

            // optional: reject duplicate transaction early
            if (await _db.Payments.AnyAsync(p => p.Transaction == dto.Transaction))
                return Conflict(new { error = "Transaction already exists" });

            var payment = new Payment
            {
                // Id left as default so EF will assign it
                Transaction = dto.Transaction,
                Amount = dto.Amount,
                InitiatorId = dto.InitiatorId,
                // set CreatedAt to provided value or server UTC now
                CreatedAt = dto.CreatedAt ?? DateTimeOffset.UtcNow,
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
                if (ex.InnerException != null)
                {
                    return Conflict(new { error = "Database update error", detail = ex.InnerException.Message });
                }
                return Conflict(new { error = "Database update error" });
            }

            var resultDto = new PaymentDto
            {
                Id = payment.Id,
                Transaction = payment.Transaction,
                Amount = payment.Amount,
                InitiatorId = payment.InitiatorId,
                InitiatorUsername = user.Username,
                CreatedAt = payment.CreatedAt,
                Completed = payment.Completed,
                Hash = payment.Hash
            };

            return Ok(resultDto);
        }
    }
}
