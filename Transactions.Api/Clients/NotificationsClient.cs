using System.Net.Http.Headers;
using SmartSave.Shared;

namespace Transactions.Api.Clients;

public sealed class NotificationsClient(
    HttpClient http,
    IConfiguration config,
    ILogger<NotificationsClient> logger)
{
    public async Task SendAsync(int userId, string message, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/notifications")
            {
                Content = JsonContent.Create(new { userId, message })
            };
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", ServiceToken.Create(config, "Transactions.Api"));
            using var response = await http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("Alert not sent: {Message}", exception.Message);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Alert timed out: {Message}", exception.Message);
        }
    }
}
