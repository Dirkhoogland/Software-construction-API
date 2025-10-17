using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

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
            var payment = await _db.Payments.FindAsync(id);
            if (payment is null) return NotFound();
            return Ok(payment);
        }

        // GET api/payments/initiator/{initiatorId} geeft payments terug voor een bepaalde initiatorId
        [HttpGet("initiator/{initiatorId:int}")]
        public async Task<IActionResult> GetByInitiatorId(int initiatorId)
        {
            var payments = await _db.Payments
                                   .Where(p => p.InitiatorId == initiatorId)
                                   .ToListAsync();

            if (payments.Count == 0) return NotFound();
            return Ok(payments);
        }

        // POST api/payments
        // zet een nieuwe payment in de database
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] Payment payment)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            // zorgt dat de database ID altijd goed komt te staan bij een nieuwe payment
            payment.Id = 0;

            // sets de created at zodat er altijd een datum in de database komt te staan als deze niet is meegegeven
            if (payment.CreatedAt == default) payment.CreatedAt = DateTimeOffset.UtcNow;

            _db.Payments.Add(payment);
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                //zoekt voor andere mogelijke fouten bij het updaten van de database
                if (ex.InnerException != null)
                {
                    return Conflict(new { error = "Database update error", detail = ex.InnerException.Message });
                }
                return Conflict(new { error = "Database update error" });
            }

            // references the GET action  hierboven zodat hij de juiste return geeft 
            return CreatedAtAction(nameof(Get), new { id = payment.Id }, payment);
        }
    }
}
