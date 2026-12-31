using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace CustomerApi;

public record Customer(string Id, string FullName, string Email);
public record CreateCustomerRequest(string? FullName, string? Email);

public class CustomerFunctions
{
    // Fake in-memory data: it resets whenever the app restarts
    private static readonly ConcurrentDictionary<string, Customer> Customers = new()
    {
        ["C001"] = new("C001", "Ada Obi", "ada@example.com"),
        ["C002"] = new("C002", "Tunde Bello", "tunde@example.com")
    };

    [Function("ListCustomers")]
    public IActionResult List(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "customers")] HttpRequest req)
        => new OkObjectResult(Customers.Values.OrderBy(c => c.Id));

    [Function("GetCustomer")]
    public IActionResult Get(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "customers/{id}")] HttpRequest req,
        string id)
        => Customers.TryGetValue(id, out var customer)
            ? new OkObjectResult(customer)
            : new NotFoundObjectResult(new { error = "Customer not found" });

    [Function("CreateCustomer")]
    public async Task<IActionResult> Create(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "customers")] HttpRequest req)
    {
        CreateCustomerRequest? body = null;
        if (req.HasJsonContentType())
        {
            try { body = await req.ReadFromJsonAsync<CreateCustomerRequest>(); }
            catch (JsonException) { }
        }

        if (string.IsNullOrWhiteSpace(body?.FullName) || string.IsNullOrWhiteSpace(body.Email))
            return new BadRequestObjectResult(new { error = "fullName and email are required" });

        var id = $"C{Guid.NewGuid():N}";
        var customer = new Customer(id, body.FullName, body.Email);
        Customers[id] = customer;
        return new CreatedResult($"/api/customers/{id}", customer);
    }
}