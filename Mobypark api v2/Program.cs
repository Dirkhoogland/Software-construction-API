using Microsoft.EntityFrameworkCore;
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

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

// Ensure database is created on startup (for dev/testing)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.Run();
