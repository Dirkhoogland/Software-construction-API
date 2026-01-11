using System.Diagnostics.CodeAnalysis;
using Mobypark_api_v2.Models.Enums;

namespace Mobypark_api_v2.Services.Security
{
    [ExcludeFromCodeCoverage]
    public static class RoleHelpers
    {
        public static bool IsSuperAdmin(Role role) => role == Role.SuperAdmin;
        public static bool IsAdmin(Role role) => role == Role.Admin || role == Role.SuperAdmin;
        public static bool IsCustomer(Role role) => role == Role.Customer;
    }
}
