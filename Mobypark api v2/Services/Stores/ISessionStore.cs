using Mobypark_api_v2.Models;

namespace Mobypark_api_v2.Services.Stores
{
    public interface ISessionStore
    {
        Task<Session?> GetByTokenAsync(string token);
        Task AddAsync(Session session);
        Task RemoveAsync(string token);
        Task<bool> IsValidAsync(string token);
    }
}
