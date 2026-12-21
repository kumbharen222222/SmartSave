using Microsoft.EntityFrameworkCore;
using SavingsGoals.Api.Clients;
using SavingsGoals.Api.Data;
using Scalar.AspNetCore;
using SmartSave.Shared;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<GoalsDb>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Db")));
builder.Services.AddSmartSaveJwt(builder.Configuration);
builder.Services.AddHttpClient<TransactionsClient>(client =>
    client.BaseAddress = new Uri(builder.Configuration["TransactionsApi:BaseUrl"]!));

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
    await scope.ServiceProvider.GetRequiredService<GoalsDb>().Database.EnsureCreatedAsync();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
