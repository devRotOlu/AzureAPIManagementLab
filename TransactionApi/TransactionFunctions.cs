using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace TransactionApi;

public record Transaction(
    string Id, string AccountId, string Type, decimal Amount,
    string Currency, string Narration, DateTimeOffset CreatedAt);

public class TransactionFunctions
{
    private static readonly Transaction[] Transactions =
    [
        new("T001", "A001", "credit", 300000.00m, "NGN", "Salary",
            DateTimeOffset.Parse("2026-12-01T09:00:00+01:00")),
        new("T002", "A001", "debit", 50000.00m, "NGN", "Rent",
            DateTimeOffset.Parse("2026-12-03T14:30:00+01:00")),
        new("T003", "A002", "credit", 80000.50m, "NGN", "Transfer",
            DateTimeOffset.Parse("2026-12-05T11:15:00+01:00"))
    ];

    [Function("ListTransactions")]
    public IActionResult List(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "transactions")] HttpRequest req)
    {
        string? accountId = req.Query["accountId"];
        var result = Transactions
            .Where(t => string.IsNullOrEmpty(accountId) || t.AccountId == accountId)
            .OrderByDescending(t => t.CreatedAt);
        return new OkObjectResult(result);
    }

    [Function("GetTransaction")]
    public IActionResult Get(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "transactions/{id}")] HttpRequest req,
        string id)
    {
        var transaction = Transactions.FirstOrDefault(t => t.Id == id);
        return transaction is null
            ? new NotFoundObjectResult(new { error = "Transaction not found" })
            : new OkObjectResult(transaction);
    }
}
