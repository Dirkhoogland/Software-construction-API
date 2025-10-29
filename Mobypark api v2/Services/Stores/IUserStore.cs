using Mobypark_api_v2.Models;

namespace Mobypark_api_v2.Services.Stores
{
    public interface IUserStore
    {
        Task<User?> GetByUsernameAsync(string username);
        Task<User?> GetByIdAsync(int id);
        Task<bool> UsernameExistsAsync(string username);
        Task AddAsync(User user);
        Task UpdateAsync(User user);
    }
}
