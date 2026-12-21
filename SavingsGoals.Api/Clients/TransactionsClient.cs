using System.Net.Http.Headers;
using SmartSave.Shared;

namespace SavingsGoals.Api.Clients;

public sealed class TransactionsClient(HttpClient http, IConfiguration config)
{
    public async Task<string?> MoveAsync(
        int userId, string direction, decimal amount, string type, string note,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/transactions/system")
            {
                Content = JsonContent.Create(new { userId, direction, amount, type, note })
            };
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", ServiceToken.Create(config, "SavingsGoals.Api"));
            using var response = await http.SendAsync(request, cancellationToken);
            return response.IsSuccessStatusCode
                ? null
                : await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (HttpRequestException)
        {
            return "Transactions service is unavailable. Try again later.";
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return "Transactions service timed out. Try again later.";
        }
    }
}
