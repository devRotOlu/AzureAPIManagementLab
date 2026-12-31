using System.Collections.Concurrent;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi(o => o.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi3_0);
var app = builder.Build();
app.MapOpenApi();

// Idempotency key -> the original request and its result
var payments = new ConcurrentDictionary<string, (PaymentRequest Request, Payment Payment)>();

app.MapPost("/api/payments", (
    [FromHeader(Name = "Idempotency-Key")] string? key,
    PaymentRequest request) =>
{
    if (string.IsNullOrWhiteSpace(key))
        return Results.BadRequest(new { error = "Idempotency-Key header is required" });

    if (string.IsNullOrWhiteSpace(request.FromAccountId) ||
        string.IsNullOrWhiteSpace(request.ToAccountId) ||
        request.Amount is not > 0 ||
        request.Currency?.Length != 3)
        return Results.BadRequest(new { error = "Invalid payment details" });

    var payment = new Payment($"P{Guid.NewGuid():N}", request.FromAccountId,
        request.ToAccountId, request.Amount.Value, request.Currency, "Accepted");

    var stored = payments.GetOrAdd(key, (request, payment));

    if (stored.Payment.Id == payment.Id)
        return Results.Created($"/api/payments/{payment.Id}", payment);

    return stored.Request == request
        ? Results.Ok(stored.Payment)
        : Results.UnprocessableEntity(new { error = "Key already used for a different payment" });
});

app.MapGet("/api/payments/{id}", (string id) =>
    payments.Values.Select(v => v.Payment).FirstOrDefault(p => p.Id == id) is { } found
        ? Results.Ok(found)
        : Results.NotFound(new { error = "Payment not found" }));

app.Run();

record PaymentRequest(string? FromAccountId, string? ToAccountId, decimal? Amount, string? Currency);
record Payment(string Id, string FromAccountId, string ToAccountId,
    decimal Amount, string Currency, string Status);
