using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;
using Mobypark_api_v2.Services;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Mobypark_api_v2.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class DiscountCodesController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IDiscountService _discountService;
        private readonly IPriceCalculator _priceCalculator;

        public DiscountCodesController(AppDbContext db, IDiscountService discountService, IPriceCalculator priceCalculator)
        {
            _db = db;
            _discountService = discountService;
            _priceCalculator = priceCalculator;
        }

        private async Task<User?> GetCurrentUserAsync()
        {
            var username = User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username)) return null;
            return await _db.Users.FirstOrDefaultAsync(u => u.Username == username);
        }

        private static bool IsAdmin(Role role) => role == Role.Admin || role == Role.SuperAdmin;

        [HttpPost("validate")]
        public async Task<IActionResult> Validate([FromBody] DiscountCodeValidateDto dto)
        {
            if (dto is null) return BadRequest(new { error = "No payload supplied" });
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (string.IsNullOrWhiteSpace(dto.Code)) return BadRequest(new { error = "Missing required field: code" });

            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null) return Unauthorized();

            var userId = dto.UserId ?? currentUser.ID;
            if (!IsAdmin(currentUser.Role) && userId != currentUser.ID) return Forbid();

            var parkingLot = await _db.ParkingLots.FindAsync(dto.ParkingLotId);
            if (parkingLot is null) return BadRequest(new { error = "Parking-Lot not found" });

            var baseCost = _priceCalculator.Calculate(parkingLot, dto.StartTime.UtcDateTime, dto.EndTime.UtcDateTime);
            var result = await _discountService.ValidateAsync(
                dto.Code,
                userId,
                dto.ParkingLotId,
                dto.StartTime,
                dto.EndTime,
                baseCost.Amount);

            // Return 200 with validity details so the UI can show reason/discount amount
            return Ok(result);
        }

        [HttpGet]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> GetAll()
        {
            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null) return Unauthorized();
            if (!IsAdmin(currentUser.Role)) return Forbid();

            var codes = await _db.DiscountCodes
                .AsNoTracking()
                .OrderBy(d => d.Id)
                .Select(d => new DiscountCodeListItemDto
                {
                    Id = d.Id,
                    Code = d.Code,
                    Type = d.Type,
                    Value = d.Value,
                    ValidFrom = d.ValidFrom,
                    ValidTo = d.ValidTo,
                    IsActive = d.IsActive,
                    MaxTotalUses = d.MaxTotalUses,
                    MaxUsesPerUser = d.MaxUsesPerUser,
                    DailyWindowStart = d.DailyWindowStart,
                    DailyWindowEnd = d.DailyWindowEnd,
                    TotalUses = d.TotalUses,
                    TotalDiscountedAmount = d.TotalDiscountedAmount,
                    CreatedAt = d.CreatedAt,
                    CreatedByUserId = d.CreatedByUserId,
                    AllowedUserIds = _db.DiscountCodeAllowedUsers
                        .AsNoTracking()
                        .Where(x => x.DiscountCodeId == d.Id)
                        .Select(x => x.UserId)
                        .ToList(),
                    AllowedParkingLotIds = _db.DiscountCodeParkingLots
                        .AsNoTracking()
                        .Where(x => x.DiscountCodeId == d.Id)
                        .Select(x => x.ParkingLotId)
                        .ToList(),
                })
                .ToListAsync();

            return Ok(codes);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Create([FromBody] DiscountCodeCreateDto dto)
        {
            if (dto is null) return BadRequest(new { error = "No payload supplied" });
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (string.IsNullOrWhiteSpace(dto.Code)) return BadRequest(new { error = "Missing required field: code" });

            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null) return Unauthorized();
            if (!IsAdmin(currentUser.Role)) return Forbid();

            var normalizedCode = dto.Code.Trim().ToUpperInvariant();

            if (dto.Percentage < 0m || dto.Percentage > 100m)
                return BadRequest(new { error = "Percentage must be between 0 and 100" });

            if (dto.DailyWindowStart.HasValue ^ dto.DailyWindowEnd.HasValue)
                return BadRequest(new { error = "DailyWindowStart and DailyWindowEnd must be provided together" });

            var exists = await _db.DiscountCodes.AsNoTracking().AnyAsync(d => d.Code == normalizedCode);
            if (exists) return Conflict(new { error = "Discount code already exists" });

            if (dto.AllowedUserIds is { Count: > 0 })
            {
                var distinctUserIds = dto.AllowedUserIds.Distinct().ToArray();
                var foundCount = await _db.Users.AsNoTracking().CountAsync(u => distinctUserIds.Contains(u.ID));
                if (foundCount != distinctUserIds.Length)
                    return BadRequest(new { error = "One or more AllowedUserIds do not exist" });
            }

            if (dto.AllowedParkingLotIds is { Count: > 0 })
            {
                var distinctLotIds = dto.AllowedParkingLotIds.Distinct().ToArray();
                var foundCount = await _db.ParkingLots.AsNoTracking().CountAsync(p => distinctLotIds.Contains(p.ID));
                if (foundCount != distinctLotIds.Length)
                    return BadRequest(new { error = "One or more AllowedParkingLotIds do not exist" });
            }

            var discount = new DiscountCode
            {
                Code = normalizedCode,
                // Current business rule: discounts are percentage-based
                Type = DiscountType.Percentage,
                Value = dto.Percentage,
                ValidFrom = dto.ValidFrom ?? DateTimeOffset.UtcNow,
                ValidTo = dto.ValidTo,
                IsActive = dto.IsActive ?? true,
                MaxTotalUses = dto.MaxTotalUses,
                MaxUsesPerUser = dto.MaxUsesPerUser,
                DailyWindowStart = dto.DailyWindowStart,
                DailyWindowEnd = dto.DailyWindowEnd,
                CreatedByUserId = currentUser.ID,
                CreatedAt = DateTimeOffset.UtcNow
            };

            if (dto.AllowedUserIds is { Count: > 0 })
            {
                foreach (var userId in dto.AllowedUserIds.Distinct())
                {
                    discount.AllowedUsers.Add(new DiscountCodeAllowedUser { UserId = userId });
                }
            }

            if (dto.AllowedParkingLotIds is { Count: > 0 })
            {
                foreach (var lotId in dto.AllowedParkingLotIds.Distinct())
                {
                    discount.AllowedParkingLots.Add(new DiscountCodeParkingLot { ParkingLotId = lotId });
                }
            }

            _db.DiscountCodes.Add(discount);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = discount.Id }, discount);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Update(int id, [FromBody] DiscountCodeUpdateDto dto)
        {
            if (dto is null) return BadRequest(new { error = "No payload supplied" });
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null) return Unauthorized();
            if (!IsAdmin(currentUser.Role)) return Forbid();

            var discount = await _db.DiscountCodes
                .Include(d => d.AllowedUsers)
                .Include(d => d.AllowedParkingLots)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (discount is null) return NotFound(new { error = "Discount code not found" });

            if (dto.Code is not null)
            {
                var normalizedCode = dto.Code.Trim().ToUpperInvariant();
                if (string.IsNullOrWhiteSpace(normalizedCode))
                    return BadRequest(new { error = "Code cannot be empty" });

                var exists = await _db.DiscountCodes.AsNoTracking().AnyAsync(d => d.Code == normalizedCode && d.Id != id);
                if (exists) return Conflict(new { error = "Discount code already exists" });

                discount.Code = normalizedCode;
            }

            if (dto.Percentage.HasValue)
            {
                if (dto.Percentage.Value < 0m || dto.Percentage.Value > 100m)
                    return BadRequest(new { error = "Percentage must be between 0 and 100" });

                discount.Type = DiscountType.Percentage;
                discount.Value = dto.Percentage.Value;
            }

            if (dto.ValidFrom.HasValue) discount.ValidFrom = dto.ValidFrom.Value;
            if (dto.ValidToWasProvided)
                discount.ValidTo = dto.ValidTo;

            if (dto.IsActive.HasValue) discount.IsActive = dto.IsActive.Value;
            if (dto.MaxTotalUsesWasProvided) discount.MaxTotalUses = dto.MaxTotalUses;
            if (dto.MaxUsesPerUserWasProvided) discount.MaxUsesPerUser = dto.MaxUsesPerUser;

            if (dto.DailyWindowStartWasProvided ^ dto.DailyWindowEndWasProvided)
                return BadRequest(new { error = "DailyWindowStart and DailyWindowEnd must be provided together" });

            if (dto.DailyWindowStartWasProvided) discount.DailyWindowStart = dto.DailyWindowStart;
            if (dto.DailyWindowEndWasProvided) discount.DailyWindowEnd = dto.DailyWindowEnd;

            if (dto.AllowedUserIdsWasProvided)
            {
                var desiredUserIds = (dto.AllowedUserIds ?? new List<int>()).Distinct().ToArray();
                if (desiredUserIds.Length > 0)
                {
                    var foundCount = await _db.Users.AsNoTracking().CountAsync(u => desiredUserIds.Contains(u.ID));
                    if (foundCount != desiredUserIds.Length)
                        return BadRequest(new { error = "One or more AllowedUserIds do not exist" });
                }

                _db.DiscountCodeAllowedUsers.RemoveRange(discount.AllowedUsers);
                discount.AllowedUsers.Clear();
                foreach (var userId in desiredUserIds)
                {
                    discount.AllowedUsers.Add(new DiscountCodeAllowedUser { DiscountCodeId = discount.Id, UserId = userId });
                }
            }

            if (dto.AllowedParkingLotIdsWasProvided)
            {
                var desiredLotIds = (dto.AllowedParkingLotIds ?? new List<int>()).Distinct().ToArray();
                if (desiredLotIds.Length > 0)
                {
                    var foundCount = await _db.ParkingLots.AsNoTracking().CountAsync(p => desiredLotIds.Contains(p.ID));
                    if (foundCount != desiredLotIds.Length)
                        return BadRequest(new { error = "One or more AllowedParkingLotIds do not exist" });
                }

                _db.DiscountCodeParkingLots.RemoveRange(discount.AllowedParkingLots);
                discount.AllowedParkingLots.Clear();
                foreach (var lotId in desiredLotIds)
                {
                    discount.AllowedParkingLots.Add(new DiscountCodeParkingLot { DiscountCodeId = discount.Id, ParkingLotId = lotId });
                }
            }

            await _db.SaveChangesAsync();
            return Ok(discount);
        }

        [HttpPost("{id:int}/deactivate")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Deactivate(int id)
        {
            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null) return Unauthorized();
            if (!IsAdmin(currentUser.Role)) return Forbid();

            var discount = await _db.DiscountCodes.FindAsync(id);
            if (discount is null) return NotFound(new { error = "Discount code not found" });

            discount.IsActive = false;
            await _db.SaveChangesAsync();

            return Ok(new { message = "Discount code has been deactivated" });
        }

        [HttpPost("{id:int}/activate")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Activate(int id)
        {
            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null) return Unauthorized();
            if (!IsAdmin(currentUser.Role)) return Forbid();

            var discount = await _db.DiscountCodes.FindAsync(id);
            if (discount is null) return NotFound(new { error = "Discount code not found" });

            discount.IsActive = true;
            await _db.SaveChangesAsync();

            return Ok(new { message = "Discount code has been activated" });
        }

        // Helper for CreatedAtAction
        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> GetById(int id)
        {
            var discount = await _db.DiscountCodes
                .Include(d => d.AllowedUsers)
                .Include(d => d.AllowedParkingLots)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (discount is null) return NotFound(new { error = "Discount code not found" });
            return Ok(discount);
        }

        public class DiscountCodeCreateDto
        {
            [Required]
            [MaxLength(64)]
            public string Code { get; set; } = null!;

            // Percentage discount (0..100)
            [Range(0.0, 100.0)]
            public decimal Percentage { get; set; }

            public DateTimeOffset? ValidFrom { get; set; }
            public DateTimeOffset? ValidTo { get; set; }

            public bool? IsActive { get; set; }

            [Range(0, int.MaxValue)]
            public int? MaxTotalUses { get; set; }

            [Range(0, int.MaxValue)]
            public int? MaxUsesPerUser { get; set; }

            public TimeSpan? DailyWindowStart { get; set; }
            public TimeSpan? DailyWindowEnd { get; set; }

            public List<int>? AllowedUserIds { get; set; }
            public List<int>? AllowedParkingLotIds { get; set; }
        }

        public class DiscountCodeUpdateDto
        {
            [MaxLength(64)]
            public string? Code { get; set; }

            [Range(0.0, 100.0)]
            public decimal? Percentage { get; set; }

            public DateTimeOffset? ValidFrom { get; set; }

            // "clear" support: when a client wants to remove ValidTo, they must send "validTo": null
            public DateTimeOffset? ValidTo { get; set; }
            public bool ValidToWasProvided { get; set; }

            public bool? IsActive { get; set; }

            [Range(0, int.MaxValue)]
            public int? MaxTotalUses { get; set; }
            public bool MaxTotalUsesWasProvided { get; set; }

            [Range(0, int.MaxValue)]
            public int? MaxUsesPerUser { get; set; }
            public bool MaxUsesPerUserWasProvided { get; set; }

            public TimeSpan? DailyWindowStart { get; set; }
            public bool DailyWindowStartWasProvided { get; set; }

            public TimeSpan? DailyWindowEnd { get; set; }
            public bool DailyWindowEndWasProvided { get; set; }

            public List<int>? AllowedUserIds { get; set; }
            public bool AllowedUserIdsWasProvided { get; set; }

            public List<int>? AllowedParkingLotIds { get; set; }
            public bool AllowedParkingLotIdsWasProvided { get; set; }
        }

        public class DiscountCodeValidateDto
        : IValidatableObject
        {
            [Required]
            [MaxLength(64)]
            public string Code { get; set; } = null!;

            [Range(1, int.MaxValue)]
            public int ParkingLotId { get; set; }

            public DateTimeOffset StartTime { get; set; }
            public DateTimeOffset EndTime { get; set; }

            // Optional: admins can validate for a specific user
            [Range(1, int.MaxValue)]
            public int? UserId { get; set; }

            public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
            {
                if (StartTime == default)
                    yield return new ValidationResult("StartTime is required", new[] { nameof(StartTime) });
                if (EndTime == default)
                    yield return new ValidationResult("EndTime is required", new[] { nameof(EndTime) });
                if (StartTime != default && EndTime != default && EndTime <= StartTime)
                    yield return new ValidationResult("EndTime must be after StartTime", new[] { nameof(EndTime) });
            }
        }

        public class DiscountCodeListItemDto
        {
            public int Id { get; set; }
            public string Code { get; set; } = null!;
            public DiscountType Type { get; set; }
            public decimal Value { get; set; }
            public DateTimeOffset ValidFrom { get; set; }
            public DateTimeOffset? ValidTo { get; set; }
            public bool IsActive { get; set; }
            public int? MaxTotalUses { get; set; }
            public int? MaxUsesPerUser { get; set; }
            public TimeSpan? DailyWindowStart { get; set; }
            public TimeSpan? DailyWindowEnd { get; set; }
            public int TotalUses { get; set; }
            public decimal TotalDiscountedAmount { get; set; }
            public DateTimeOffset CreatedAt { get; set; }
            public int? CreatedByUserId { get; set; }
            public List<int> AllowedUserIds { get; set; } = new();
            public List<int> AllowedParkingLotIds { get; set; } = new();
        }
    }
}
