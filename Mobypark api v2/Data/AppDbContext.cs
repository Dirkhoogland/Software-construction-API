using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Mobypark_api_v2.Models.Session> Sessions { get; set; }
}