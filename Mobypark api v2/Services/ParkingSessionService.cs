using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;


namespace Mobypark_api_v2.Services
{
    public class ParkingSessionService
    {
        private readonly AppDbContext _context;

        public ParkingSessionService(AppDbContext context)
        {
            _context = context;
        }


        public async Task<IEnumerable<ParkingSession>> GetAllFromUserSessionAsync(string username)
        {
            return await _context.ParkingSessions
                .Where(s => s.User == username)
                .ToListAsync();
        }
        public async Task<ParkingSession> StartSessionAsync(int lotId, string plate, string username)
        {
            // Controleer of er al een actieve sessie is voor deze auto
            if (await _context.ParkingSessions.AnyAsync(s => s.LicensePlate == plate 
                && s.Stopped == null 
                && s.ParkingLotId == lotId))
            {
                throw new InvalidOperationException("Session already active for this license plate.");
            }

            var session = new ParkingSession
            {
                LicensePlate = plate,
                Started = DateTime.UtcNow,
                ParkingLotId = lotId,
                User = username
            };

            _context.ParkingSessions.Add(session);
            await _context.SaveChangesAsync();

            return session;
        }

        // Stop een actieve parking sessie
        public async Task<ParkingSession> StopSessionAsync(int lotId, string plate)
        {
            var session = await _context.ParkingSessions
                .FirstOrDefaultAsync(s => s.LicensePlate == plate && s.Stopped == null && s.ParkingLotId == lotId);

            if (session == null)
                throw new InvalidOperationException("No active session found for this plate.");

            session.Stopped = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return session;
        }

        // Haal alle sessies op voor een bepaald parking lot
        public async Task<IEnumerable<ParkingSession>> GetAllAsync(int lotId)
        {
            return await _context.ParkingSessions
                .Where(s => s.ParkingLotId == lotId)
                .ToListAsync();
        }

        // Haal sessie op via ID
        public async Task<ParkingSession?> GetByIdAsync(int lotId, int sessionId)
        {
            return await _context.ParkingSessions
                .FirstOrDefaultAsync(s => s.ParkingLotId == lotId && s.Id == sessionId);
        }

        // Verwijder een sessie
        public async Task<bool> DeleteSessionAsync(int lotId, int sessionId)
        {
            var session = await _context.ParkingSessions
                .FirstOrDefaultAsync(s => s.ParkingLotId == lotId && s.Id == sessionId);

            if (session == null) return false;

            _context.ParkingSessions.Remove(session);
            await _context.SaveChangesAsync();

            return true;
        }
    }
}