using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mobypark_api_v2.Models
{
    public class Refund
    {
        [Key]
        public long Id { get; set;}
        public long PaymentId { get; set; }
        [ForeignKey(nameof(PaymentId))]
        public Payment Payment { get; set;} = null!;
        public DateTimeOffset RefundCreatedAt { get; set; }
    }
}
// include required!

// var refunds = await _context.Refunds
//     .Include(r => r.Payment)
//     .ToListAsync();

// var refund = await _context.Refunds
//     .Include(r => r.Payment)
//     .FirstOrDefaultAsync(r => r.RefundId == id);