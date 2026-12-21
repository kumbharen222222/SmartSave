using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using SmartSave.Shared;
using Transactions.Api.Clients;
using Transactions.Api.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<TransactionsDb>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Db")));
builder.Services.AddSmartSaveJwt(builder.Configuration);
builder.Services.AddHttpClient<AccountsClient>(client =>
    client.BaseAddress = new Uri(builder.Configuration["AccountsApi:BaseUrl"]!));
builder.Services.AddHttpClient<NotificationsClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["NotificationsApi:BaseUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(2);
});

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
    await scope.ServiceProvider.GetRequiredService<TransactionsDb>().Database.EnsureCreatedAsync();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
