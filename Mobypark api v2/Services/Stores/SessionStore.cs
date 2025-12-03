using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models;

namespace Mobypark_api_v2
{
    public class SessionStore : ISessionStore
    {
        private readonly AppDbContext _context;

        public SessionStore(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Session?> GetByTokenAsync(string token)
        {
            return await _context.Sessions.AsNoTracking().FirstOrDefaultAsync(s => s.Token == token);
        }

        public async Task AddAsync(Session session)
        {
            _context.Sessions.Add(session);
            await _context.SaveChangesAsync();
        }

        public async Task RemoveAsync(string token)
        {
            var existing = await _context.Sessions.FirstOrDefaultAsync(s => s.Token == token);
            if (existing != null)
            {
                _context.Sessions.Remove(existing);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> IsValidAsync(string token)
        {
            var session = await _context.Sessions.AsNoTracking().FirstOrDefaultAsync(s => s.Token == token);
            return session != null && session.DateTimeExp > DateTime.UtcNow;
        }

        public async Task UpdateUsernameAsync(string token, string newUsername)
        {
            var existing = await _context.Sessions.FirstOrDefaultAsync(s => s.Token == token);
            if (existing != null)
            {
                existing.Username = newUsername;
                await _context.SaveChangesAsync();
            }
        }
    }
}
