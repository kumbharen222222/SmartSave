using System.Net;
using System.Net.Http.Headers;
using SmartSave.Shared;

namespace Transactions.Api.Clients;

public sealed record AccountDto(int UserId, string AccountNumber, string HolderName, decimal Balance);

public sealed class AccountsClient(HttpClient http, IConfiguration config)
{
    public Task<AccountDto?> GetByUserAsync(int userId, CancellationToken cancellationToken = default) =>
        GetAsync($"api/accounts/by-user/{userId}", cancellationToken);

    public Task<AccountDto?> GetByNumberAsync(string number, CancellationToken cancellationToken = default) =>
        GetAsync($"api/accounts/by-number/{Uri.EscapeDataString(number)}", cancellationToken);

    public async Task<(AccountDto? Account, string? Error)> MoveAsync(
        string number, string direction, decimal amount, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Post,
            $"api/accounts/{Uri.EscapeDataString(number)}/{direction}",
            new { amount });
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return (null, await response.Content.ReadAsStringAsync(cancellationToken));
        return (await response.Content.ReadFromJsonAsync<AccountDto>(cancellationToken: cancellationToken), null);
    }

    private async Task<AccountDto?> GetAsync(string url, CancellationToken cancellationToken)
    {
        using var response = await http.SendAsync(CreateRequest(HttpMethod.Get, url), cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<AccountDto>(cancellationToken: cancellationToken);
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string url, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null) request.Content = JsonContent.Create(body);
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", ServiceToken.Create(config, "Transactions.Api"));
        return request;
    }
}
