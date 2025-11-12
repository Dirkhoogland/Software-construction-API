using Mobypark_api_v2.Models;

namespace Mobypark_api_v2
{
    public interface ISessionStore
    {
        Task<Session?> GetByTokenAsync(string token);
        Task AddAsync(Session session);
        Task RemoveAsync(string token);
        Task<bool> IsValidAsync(string token);
        // Update only the username for a given session token (used when user renames username)
        Task UpdateUsernameAsync(string token, string newUsername);
    }
}
