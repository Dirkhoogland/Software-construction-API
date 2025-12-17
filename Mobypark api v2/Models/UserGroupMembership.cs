using System.ComponentModel.DataAnnotations.Schema;

namespace Mobypark_api_v2.Models
{
    public class UserGroupMembership
    {
        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }

        public int UserGroupId { get; set; }
        [ForeignKey(nameof(UserGroupId))]
        public UserGroup? UserGroup { get; set; }
    }
}
