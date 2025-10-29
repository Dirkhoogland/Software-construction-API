using ParkingAPI.Models;
using System.Collections.Concurrent;

namespace ParkingAPI.Services
{
    public class ParkingSessionService
    {
        private readonly ConcurrentDictionary<int, List<ParkingSession>> _sessions 
            = new ConcurrentDictionary<int, List<ParkingSession>>();

        private int _nextId = 1;

        public ParkingSession StartSession(int lotId, string plate, string username)
        {
            var sessions = _sessions.GetOrAdd(lotId, new List<ParkingSession>());

            if (sessions.Any(s => s.LicensePlate == plate && s.Stopped == null))
                throw new InvalidOperationException("Session already active for this license plate.");

            var session = new ParkingSession
            {
                Id = _nextId++,
                LicensePlate = plate,
                Started = DateTime.UtcNow,
                ParkingLotId = lotId,
                User = username
            };

            sessions.Add(session);
            return session;
        }

        public ParkingSession StopSession(int lotId, string plate)
        {
            if (!_sessions.TryGetValue(lotId, out var sessions))
                throw new KeyNotFoundException("No sessions for this parking lot.");

            var session = sessions.FirstOrDefault(s => s.LicensePlate == plate && s.Stopped == null);
            if (session == null)
                throw new InvalidOperationException("No active session found for this plate.");

            session.Stopped = DateTime.UtcNow;
            return session;
        }

        public IEnumerable<ParkingSession> GetAll(int lotId)
        {
            _sessions.TryGetValue(lotId, out var sessions);
            return sessions ?? Enumerable.Empty<ParkingSession>();
        }

        public ParkingSession? GetById(int lotId, int sessionId)
        {
            if (_sessions.TryGetValue(lotId, out var sessions))
                return sessions.FirstOrDefault(s => s.Id == sessionId);
            return null;
        }

        public bool DeleteSession(int lotId, int sessionId)
        {
            if (!_sessions.TryGetValue(lotId, out var sessions))
                return false;

            var session = sessions.FirstOrDefault(s => s.Id == sessionId);
            if (session == null) return false;

            sessions.Remove(session);
            return true;
        }
    }
}
