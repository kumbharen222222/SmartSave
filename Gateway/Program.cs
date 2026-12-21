using SmartSave.Shared;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSmartSaveJwt(builder.Configuration);
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/", () => Results.Ok(new { service = "SmartSave Gateway", status = "healthy" }));
app.MapReverseProxy();

app.Run();
