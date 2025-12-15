using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace Mobypark_api_v2.Models
{
    public class Reservation
    {
        [Key]
        public int ID { get; set; }

        [Required]
        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        
        public User? User { get; set; }

        [Required]
        public int ParkingLotId { get; set; }
        [ForeignKey(nameof(ParkingLotId))]
        public ParkingLot? ParkingLot { get; set; }


        public DateTimeOffset StartTime { get; set; }


        public DateTimeOffset EndTime { get; set; }


        public Status Status { get; set; } = Status.Pending;


        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public decimal Cost { get; set; }
        public override string ToString()
        {
            return
            $"Reservation #{ID},\nUser: {UserId},\nParkingLot: {ParkingLotId},\n" +
            $"Start: {StartTime:u},\nEnd: {EndTime:u},\nStatus: {Status},\n" +
            $"Cost: {Cost:C},\nCreatedAt: {CreatedAt:u}";;
        }
    }
}