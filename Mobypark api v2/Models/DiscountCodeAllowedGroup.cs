using System.ComponentModel.DataAnnotations.Schema;

namespace Mobypark_api_v2.Models
{
    public class DiscountCodeAllowedGroup
    {
        public int DiscountCodeId { get; set; }
        [ForeignKey(nameof(DiscountCodeId))]
        public DiscountCode? DiscountCode { get; set; }

        public int UserGroupId { get; set; }
        [ForeignKey(nameof(UserGroupId))]
        public UserGroup? UserGroup { get; set; }
    }
}
