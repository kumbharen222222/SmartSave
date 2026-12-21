using Microsoft.EntityFrameworkCore;
using Notifications.Api.Data;
using Scalar.AspNetCore;
using SmartSave.Shared;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<NotificationsDb>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Db")));
builder.Services.AddSmartSaveJwt(builder.Configuration);

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
    await scope.ServiceProvider.GetRequiredService<NotificationsDb>().Database.EnsureCreatedAsync();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
