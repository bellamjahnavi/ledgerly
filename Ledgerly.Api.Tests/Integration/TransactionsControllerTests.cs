using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Ledgerly.Api.DTOs;
using Ledgerly.Api.DTOs.Auth;
using Ledgerly.Api.DTOs.Categories;
using Ledgerly.Api.DTOs.Transactions;
using Ledgerly.Api.Models;

namespace Ledgerly.Api.Tests.Integration;

public class TransactionsControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public TransactionsControllerTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> RegisterAndGetTokenAsync()
    {
        var email = $"user-{Guid.NewGuid():N}@example.com";
        var response = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            Email = email,
            Password = "Passw0rd!",
            ConfirmPassword = "Passw0rd!"
        });

        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        return auth!.Token;
    }

    [Fact]
    public async Task GetTransactions_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/transactions");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateThenListTransactions_ReturnsCreatedTransactionWithRunningBalance()
    {
        var token = await RegisterAndGetTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var categories = await _client.GetFromJsonAsync<List<CategoryDto>>("/api/categories");
        var salary = categories!.Single(c => c.Name == "Salary");

        var createResponse = await _client.PostAsJsonAsync("/api/transactions", new CreateTransactionDto
        {
            Date = new DateTime(2026, 3, 1),
            Amount = 2500m,
            Type = TransactionType.Income,
            Description = "Paycheck",
            PaymentMethod = "Bank Transfer",
            CategoryId = salary.Id
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<TransactionDto>();
        Assert.NotNull(created);
        Assert.Equal(2500m, created!.RunningBalance);

        var listResponse = await _client.GetAsync("/api/transactions");
        listResponse.EnsureSuccessStatusCode();
        var page = await listResponse.Content.ReadFromJsonAsync<PagedResultDto<TransactionDto>>();

        Assert.NotNull(page);
        Assert.Single(page!.Items);
        Assert.Equal(created.Id, page.Items[0].Id);
        Assert.Equal("Salary", page.Items[0].CategoryName);
    }

    [Fact]
    public async Task CreateTransaction_WithInvalidCategory_ReturnsBadRequest()
    {
        var token = await RegisterAndGetTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.PostAsJsonAsync("/api/transactions", new CreateTransactionDto
        {
            Date = DateTime.UtcNow,
            Amount = 10m,
            Type = TransactionType.Expense,
            PaymentMethod = "Cash",
            CategoryId = 999999
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
