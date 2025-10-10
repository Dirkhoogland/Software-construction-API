using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models;

namespace Mobypark_api_v2.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>().HasData(
                new User { UserId = 1, Username = "Dirk", Password = "password1", Rank = "Admin" },
                new User { UserId = 2, Username = "bob", Password = "password2" },
                new User { UserId = 3, Username = "charlie", Password = "password3" }
            );
        }
    }
}
