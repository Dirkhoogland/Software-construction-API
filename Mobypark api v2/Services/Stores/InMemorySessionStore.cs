using System.Collections.Concurrent;
using Mobypark_api_v2.Models;

namespace Mobypark_api_v2.Services.Stores
{
    public class InMemorySessionStore : ISessionStore
    {
        private readonly ConcurrentDictionary<string, Session> _sessions = new();

        public Task<Session?> GetByTokenAsync(string token)
        {
            _sessions.TryGetValue(token, out var session);
            if (session != null && session.DateTimeExp <= DateTime.UtcNow)
            {
                _sessions.TryRemove(token, out _);
                session = null;
            }
            return Task.FromResult(session);
        }

        public Task AddAsync(Session session)
        {
            _sessions[session.Token] = session;
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string token)
        {
            _sessions.TryRemove(token, out _);
            return Task.CompletedTask;
        }

        public Task<bool> IsValidAsync(string token)
        {
            var valid = _sessions.TryGetValue(token, out var session) && session.DateTimeExp > DateTime.UtcNow;
            return Task.FromResult(valid);
        }
    }
}
