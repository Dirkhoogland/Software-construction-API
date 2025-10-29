using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models;

namespace Mobypark_api_v2.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
    }
}