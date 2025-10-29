using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Data; // ✅ deze hoort bij de namespace hierboven
using Mobypark_api_v2.Services;




var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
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