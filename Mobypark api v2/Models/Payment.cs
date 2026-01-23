using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mobypark_api_v2.Models
{
    public class Payment
    {
        [Key]
        public long Id { get; set; }

        [Required]
        [MaxLength(128)]
        public string Transaction { get; set; } = null!;

        [Required]
        [Precision(18, 2)]
        public decimal Amount { get; set; }

        // FK to User.ID
        public int? InitiatorId { get; set; }

        // navigation property, explicitly tied to the FK
        [ForeignKey(nameof(InitiatorId))]
        public User? InitiatorUser { get; set; }

        // A payment can be linked to either a Reservation OR a ParkingSession.
        public int? ReservationId { get; set; }

        [ForeignKey(nameof(ReservationId))]
        public Reservation? Reservation { get; set; }

        public int? ParkingSessionId { get; set; }

        [ForeignKey(nameof(ParkingSessionId))]
        public ParkingSession? ParkingSession { get; set; }

        [Required]
        public DateTimeOffset CreatedAt { get; set; }

        public bool Completed { get; set; } = false;

        [MaxLength(256)]
        public string? Hash { get; set; }

        public BillingInformation? BillingInformation { get; set; }
        public override string ToString()
        {
            return $"Transaction: {Transaction},\nAmount: {Amount:C},\nInitiatorId: {InitiatorId},\n"
            + $"ReservationId: {ReservationId},\nParkingSessionId: {ParkingSessionId},\nCreatedAt: {CreatedAt:u},\nCompleted: {Completed},";
        }
    }
}