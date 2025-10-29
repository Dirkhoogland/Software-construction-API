using System.Collections.Concurrent;
using Mobypark_api_v2.Models;
using System.Linq;

namespace Mobypark_api_v2.Services.Stores
{
    public class InMemoryUserStore : IUserStore
    {
        private readonly ConcurrentDictionary<string, User> _users = new(StringComparer.OrdinalIgnoreCase);
        private int _seqId = 1;

        public Task<bool> UsernameExistsAsync(string username) => Task.FromResult(_users.ContainsKey(username));

        public Task AddAsync(User user)
        {
            user.ID = _seqId++;
            _users[user.Username] = user;
            return Task.CompletedTask;
        }

        public Task<User?> GetByUsernameAsync(string username)
        {
            _users.TryGetValue(username, out var user);
            return Task.FromResult(user);
        }

        public Task<User?> GetByIdAsync(int id)
        {
            var user = _users.Values.FirstOrDefault(u => u.ID == id);
            return Task.FromResult(user);
        }

        public Task UpdateAsync(User user)
        {
            _users[user.Username] = user;
            return Task.CompletedTask;
        }

        public IEnumerable<User> GetAll() => _users.Values;
    }
}
