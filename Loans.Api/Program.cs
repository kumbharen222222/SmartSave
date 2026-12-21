using Loans.Api.Clients;
using Loans.Api.Data;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using SmartSave.Shared;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<LoansDb>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Db")));
builder.Services.AddSmartSaveJwt(builder.Configuration);
builder.Services.AddHttpClient<TransactionsClient>(client =>
    client.BaseAddress = new Uri(builder.Configuration["TransactionsApi:BaseUrl"]!));
builder.Services.AddHttpClient<NotificationsClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["NotificationsApi:BaseUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(2);
});

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LoansDb>();
    await db.Database.EnsureCreatedAsync();
    await db.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS "LoanDocuments" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_LoanDocuments" PRIMARY KEY AUTOINCREMENT,
            "LoanId" INTEGER NOT NULL,
            "DocumentType" TEXT NOT NULL,
            "IsProvided" INTEGER NOT NULL,
            CONSTRAINT "FK_LoanDocuments_Loans_LoanId"
                FOREIGN KEY ("LoanId") REFERENCES "Loans" ("Id") ON DELETE CASCADE
        );
        """);
    await db.Database.ExecuteSqlRawAsync("""
        CREATE INDEX IF NOT EXISTS "IX_LoanDocuments_LoanId"
        ON "LoanDocuments" ("LoanId");
        """);
    await db.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS "LoanRejections" (
            "LoanId" INTEGER NOT NULL CONSTRAINT "PK_LoanRejections" PRIMARY KEY,
            "Reason" TEXT NOT NULL,
            "CreatedAt" TEXT NOT NULL,
            CONSTRAINT "FK_LoanRejections_Loans_LoanId"
                FOREIGN KEY ("LoanId") REFERENCES "Loans" ("Id") ON DELETE CASCADE
        );
        """);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
