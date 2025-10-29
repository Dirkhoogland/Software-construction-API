using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Services;
using Mobypark_api_v2.Services.Stores;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=MobyparkDatabase.db"));
builder.Services.AddControllers();
// Auth-related services (in-memory stores & hashing)
builder.Services.AddScoped<Mobypark_api_v2.Services.Security.IPasswordHasher, Mobypark_api_v2.Services.Security.BcryptPasswordHasher>();
builder.Services.AddScoped<IUserStore, UserStore>();
builder.Services.AddScoped<ISessionStore, SessionStore>();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register database (optioneel)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=MobyparkDatabase.db"));

// ✅ Register ParkingSessionService
builder.Services.AddScoped<ParkingSessionService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();
