using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models;
using ParkingAPI.Models;

namespace Mobypark_api_v2.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // DbSet voor gebruikers
        public DbSet<User> Users { get; set; } = null!;

        // DbSet voor parking sessies
        public DbSet<ParkingSession> ParkingSessions { get; set; } = null!;
    }
}