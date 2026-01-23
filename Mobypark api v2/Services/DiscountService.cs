using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;

namespace Mobypark_api_v2.Services
{
    public record DiscountValidationResult(bool IsValid, string? Error, decimal DiscountAmount, decimal FinalAmount);

    public interface IDiscountService
    {
        Task<DiscountValidationResult> ValidateAsync(string code, int userId, int parkingLotId, DateTimeOffset startUtc, DateTimeOffset endUtc, decimal originalAmount);
        Task ApplyToReservationAsync(Reservation reservation, string code, int userId);
        Task ConfirmReservationDiscountAsync(int reservationId);

        Task ApplyToParkingSessionAsync(int parkingSessionId, string code, int userId, decimal originalAmount);
        Task ConfirmParkingSessionDiscountAsync(int parkingSessionId);
    }

    public class DiscountService : IDiscountService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<DiscountService> _logger;

        public DiscountService(AppDbContext db, ILogger<DiscountService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<DiscountValidationResult> ValidateAsync(string code, int userId, int parkingLotId, DateTimeOffset startUtc, DateTimeOffset endUtc, decimal originalAmount)
        {
            if (string.IsNullOrWhiteSpace(code))
                return new DiscountValidationResult(false, "Missing discount code", 0m, originalAmount);

            var normalized = Normalize(code);
            var now = DateTimeOffset.UtcNow;

            var discount = await _db.DiscountCodes
                .Include(d => d.AllowedParkingLots)
                .Include(d => d.AllowedUsers)
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Code == normalized);

            if (discount is null)
                return new DiscountValidationResult(false, "Invalid discount code", 0m, originalAmount);

            if (!discount.IsActive)
                return new DiscountValidationResult(false, "Discount code is inactive", 0m, originalAmount);

            if (now < discount.ValidFrom)
                return new DiscountValidationResult(false, "Discount code is not active yet", 0m, originalAmount);

            if (discount.ValidTo.HasValue && now > discount.ValidTo.Value)
                return new DiscountValidationResult(false, "Discount code has expired", 0m, originalAmount);

            if (discount.MaxTotalUses.HasValue && discount.TotalUses >= discount.MaxTotalUses.Value)
                return new DiscountValidationResult(false, "Discount code usage limit reached", 0m, originalAmount);

            if (discount.MaxUsesPerUser.HasValue)
            {
                var usedByUser = await _db.DiscountUsages.AsNoTracking()
                    .CountAsync(u => u.DiscountCodeId == discount.Id && u.UserId == userId && u.Status != DiscountUsageStatus.Reverted);

                if (usedByUser >= discount.MaxUsesPerUser.Value)
                    return new DiscountValidationResult(false, "Discount code per-user limit reached", 0m, originalAmount);
            }

            if (discount.AllowedParkingLots.Count > 0)
            {
                var ok = discount.AllowedParkingLots.Any(x => x.ParkingLotId == parkingLotId);
                if (!ok)
                    return new DiscountValidationResult(false, "Discount code not valid for this location", 0m, originalAmount);
            }

            if (discount.DailyWindowStart.HasValue && discount.DailyWindowEnd.HasValue)
            {
                if (!IsWithinDailyWindow(startUtc, endUtc, discount.DailyWindowStart.Value, discount.DailyWindowEnd.Value))
                    return new DiscountValidationResult(false, "Discount code not valid for this time window", 0m, originalAmount);
            }

            if (discount.AllowedUsers.Count > 0)
            {
                var ok = discount.AllowedUsers.Any(x => x.UserId == userId);
                if (!ok)
                    return new DiscountValidationResult(false, "Discount code not valid for this user", 0m, originalAmount);
            }

            var discountAmount = CalculateDiscountAmount(discount, originalAmount);
            var final = Math.Max(0m, originalAmount - discountAmount);
            return new DiscountValidationResult(true, null, discountAmount, final);
        }

        public async Task ApplyToReservationAsync(Reservation reservation, string code, int userId)
        {
            // reservation must already have ParkingLotId/Start/End/Original base cost filled in by caller
            var normalized = Normalize(code);

            // Simple retry to handle optimistic concurrency
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                using var tx = await _db.Database.BeginTransactionAsync();

                var discount = await _db.DiscountCodes
                    .Include(d => d.AllowedParkingLots)
                    .Include(d => d.AllowedUsers)
                    .FirstOrDefaultAsync(d => d.Code == normalized);

                if (discount is null) throw new InvalidOperationException("Invalid discount code");

                var validation = await ValidateAsync(discount.Code, userId, reservation.ParkingLotId, reservation.StartTime, reservation.EndTime, reservation.OriginalCost ?? reservation.Cost);
                if (!validation.IsValid)
                    throw new InvalidOperationException(validation.Error ?? "Discount code invalid");

                // Ensure one usage per reservation
                var existingUsage = await _db.DiscountUsages
                    .FirstOrDefaultAsync(u => u.DiscountCodeId == discount.Id && u.ReservationId == reservation.ID);

                reservation.DiscountCodeId = discount.Id;
                reservation.DiscountCode = discount;
                reservation.DiscountAmount = validation.DiscountAmount;
                reservation.Cost = validation.FinalAmount;

                if (existingUsage is null)
                {
                    var usage = new DiscountUsage
                    {
                        DiscountCodeId = discount.Id,
                        UserId = userId,
                        ReservationId = reservation.ID,
                        UsedAt = DateTimeOffset.UtcNow,
                        OriginalAmount = reservation.OriginalCost ?? reservation.Cost + validation.DiscountAmount,
                        DiscountAmount = validation.DiscountAmount,
                        FinalAmount = validation.FinalAmount,
                        Status = DiscountUsageStatus.Reserved
                    };

                    _db.DiscountUsages.Add(usage);
                    discount.TotalUses += 1;
                    discount.TotalDiscountedAmount += validation.DiscountAmount;

                    _logger.LogInformation("[Discount] Reserved code {Code} for user {UserId} reservation {ReservationId}. Discount={DiscountAmount}", discount.Code, userId, reservation.ID, validation.DiscountAmount);
                }
                else
                {
                    // Update usage amounts if reservation was edited
                    existingUsage.OriginalAmount = reservation.OriginalCost ?? existingUsage.OriginalAmount;
                    existingUsage.DiscountAmount = validation.DiscountAmount;
                    existingUsage.FinalAmount = validation.FinalAmount;
                }

                try
                {
                    await _db.SaveChangesAsync();
                    await tx.CommitAsync();
                    return;
                }
                catch (DbUpdateConcurrencyException) when (attempt < 3)
                {
                    await tx.RollbackAsync();
                    continue;
                }
            }

            throw new InvalidOperationException("Failed to apply discount due to concurrent updates. Try again.");
        }

        public async Task ConfirmReservationDiscountAsync(int reservationId)
        {
            var usage = await _db.DiscountUsages
                .Include(u => u.DiscountCode)
                .FirstOrDefaultAsync(u => u.ReservationId == reservationId && u.Status == DiscountUsageStatus.Reserved);

            if (usage is null) return;

            usage.Status = DiscountUsageStatus.Confirmed;
            usage.ConfirmedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync();

            _logger.LogInformation("[Discount] Confirmed code {Code} for reservation {ReservationId}", usage.DiscountCode?.Code, reservationId);
        }

        public async Task ApplyToParkingSessionAsync(int parkingSessionId, string code, int userId, decimal originalAmount)
        {
            var normalized = Normalize(code);

            for (int attempt = 1; attempt <= 3; attempt++)
            {
                using var tx = await _db.Database.BeginTransactionAsync();

                var session = await _db.ParkingSessions
                    .FirstOrDefaultAsync(s => s.Id == parkingSessionId);

                if (session is null)
                    throw new InvalidOperationException("Parking session not found");

                if (!session.Stopped.HasValue)
                    throw new InvalidOperationException("Parking session must be stopped before applying discount");

                var discount = await _db.DiscountCodes
                    .Include(d => d.AllowedParkingLots)
                    .Include(d => d.AllowedUsers)
                    .FirstOrDefaultAsync(d => d.Code == normalized);

                if (discount is null) throw new InvalidOperationException("Invalid discount code");

                var startUtc = new DateTimeOffset(DateTime.SpecifyKind(session.Started, DateTimeKind.Utc));
                var endUtc = new DateTimeOffset(DateTime.SpecifyKind(session.Stopped.Value, DateTimeKind.Utc));

                var validation = await ValidateAsync(discount.Code, userId, session.ParkingLotId, startUtc, endUtc, originalAmount);
                if (!validation.IsValid)
                    throw new InvalidOperationException(validation.Error ?? "Discount code invalid");

                var existingUsage = await _db.DiscountUsages
                    .FirstOrDefaultAsync(u => u.DiscountCodeId == discount.Id && u.ParkingSessionId == session.Id);

                session.DiscountCodeId = discount.Id;
                session.OriginalAmount = originalAmount;
                session.DiscountAmount = validation.DiscountAmount;
                session.FinalAmount = validation.FinalAmount;

                if (existingUsage is null)
                {
                    var usage = new DiscountUsage
                    {
                        DiscountCodeId = discount.Id,
                        UserId = userId,
                        ReservationId = null,
                        ParkingSessionId = session.Id,
                        UsedAt = DateTimeOffset.UtcNow,
                        OriginalAmount = originalAmount,
                        DiscountAmount = validation.DiscountAmount,
                        FinalAmount = validation.FinalAmount,
                        Status = DiscountUsageStatus.Reserved
                    };

                    _db.DiscountUsages.Add(usage);
                    discount.TotalUses += 1;
                    discount.TotalDiscountedAmount += validation.DiscountAmount;

                    _logger.LogInformation("[Discount] Reserved code {Code} for user {UserId} parking session {ParkingSessionId}. Discount={DiscountAmount}", discount.Code, userId, session.Id, validation.DiscountAmount);
                }
                else
                {
                    existingUsage.OriginalAmount = originalAmount;
                    existingUsage.DiscountAmount = validation.DiscountAmount;
                    existingUsage.FinalAmount = validation.FinalAmount;
                }

                try
                {
                    await _db.SaveChangesAsync();
                    await tx.CommitAsync();
                    return;
                }
                catch (DbUpdateConcurrencyException) when (attempt < 3)
                {
                    await tx.RollbackAsync();
                    continue;
                }
            }

            throw new InvalidOperationException("Failed to apply discount due to concurrent updates. Try again.");
        }

        public async Task ConfirmParkingSessionDiscountAsync(int parkingSessionId)
        {
            var usage = await _db.DiscountUsages
                .Include(u => u.DiscountCode)
                .FirstOrDefaultAsync(u => u.ParkingSessionId == parkingSessionId && u.Status == DiscountUsageStatus.Reserved);

            if (usage is null) return;

            usage.Status = DiscountUsageStatus.Confirmed;
            usage.ConfirmedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync();

            _logger.LogInformation("[Discount] Confirmed code {Code} for parking session {ParkingSessionId}", usage.DiscountCode?.Code, parkingSessionId);
        }

        private static string Normalize(string code) => code.Trim().ToUpperInvariant();

        private static decimal CalculateDiscountAmount(DiscountCode discount, decimal originalAmount)
        {
            if (originalAmount <= 0m) return 0m;

            decimal amount;
            switch (discount.Type)
            {
                case DiscountType.Percentage:
                    amount = Math.Round(originalAmount * (discount.Value / 100m), 2, MidpointRounding.AwayFromZero);
                    break;
                case DiscountType.FixedAmount:
                    amount = Math.Round(discount.Value, 2, MidpointRounding.AwayFromZero);
                    break;
                default:
                    amount = 0m;
                    break;
            }

            if (amount < 0m) amount = 0m;
            if (amount > originalAmount) amount = originalAmount;
            return amount;
        }

        private static bool IsWithinDailyWindow(DateTimeOffset startUtc, DateTimeOffset endUtc, TimeSpan windowStart, TimeSpan windowEnd)
        {
            var startTod = startUtc.TimeOfDay;
            var endTod = endUtc.TimeOfDay;

            // Same-day window: 09:00-17:00
            if (windowStart <= windowEnd)
            {
                return startTod >= windowStart && endTod <= windowEnd;
            }

            // Overnight window: 22:00-06:00
            bool InOvernight(TimeSpan t) => t >= windowStart || t <= windowEnd;
            return InOvernight(startTod) && InOvernight(endTod);
        }
    }
}
