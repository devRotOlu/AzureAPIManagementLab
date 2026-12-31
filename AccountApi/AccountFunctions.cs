using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace AccountApi;

public record Account(string Id, string CustomerId, string Currency, decimal Balance);
public record CreateAccountRequest(string? CustomerId, string? Currency);

public class AccountFunctions
{
    private static readonly ConcurrentDictionary<string, Account> Accounts = new()
    {
        ["A001"] = new("A001", "C001", "NGN", 250000.00m),
        ["A002"] = new("A002", "C002", "NGN", 80000.50m)
    };

    [Function("ListAccounts")]
    public IActionResult List(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "accounts")] HttpRequest req)
    {
        string? customerId = req.Query["customerId"];
        var result = Accounts.Values
            .Where(a => string.IsNullOrEmpty(customerId) || a.CustomerId == customerId)
            .OrderBy(a => a.Id);
        return new OkObjectResult(result);
    }

    [Function("GetAccount")]
    public IActionResult Get(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "accounts/{id}")] HttpRequest req,
        string id)
        => Accounts.TryGetValue(id, out var account)
            ? new OkObjectResult(account)
            : new NotFoundObjectResult(new { error = "Account not found" });

    [Function("CreateAccount")]
    public async Task<IActionResult> Create(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "accounts")] HttpRequest req)
    {
        CreateAccountRequest? body = null;
        if (req.HasJsonContentType())
        {
            try { body = await req.ReadFromJsonAsync<CreateAccountRequest>(); }
            catch (JsonException) { }
        }

        if (string.IsNullOrWhiteSpace(body?.CustomerId) || body.Currency?.Length != 3)
            return new BadRequestObjectResult(
                new { error = "customerId and a 3-letter currency are required" });

        var id = $"A{Guid.NewGuid():N}";
        var account = new Account(id, body.CustomerId, body.Currency.ToUpperInvariant(), 0m);
        Accounts[id] = account;
        return new CreatedResult($"/api/accounts/{id}", account);
    }
}
