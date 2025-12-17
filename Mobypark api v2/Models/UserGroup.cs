using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Mobypark_api_v2.Models
{
    public class UserGroup
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(64)]
        public string Name { get; set; } = null!;

        public bool IsActive { get; set; } = true;

        public ICollection<UserGroupMembership> Members { get; set; } = new List<UserGroupMembership>();
        public ICollection<DiscountCodeAllowedGroup> DiscountCodes { get; set; } = new List<DiscountCodeAllowedGroup>();
    }
}
