using System.Data;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HisobPro.Infrastructure.Data;
using HisobPro.Infrastructure.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.DataProtection;
using Xunit;

namespace HisobPro.IntegrationTests;

public sealed class CoreFinanceFlowTests : IAsyncLifetime
{
    private readonly string _databaseName = $"HisobPro_Test_{Guid.NewGuid():N}";
    private readonly string _keysDirectory = Path.Combine(Path.GetTempPath(), $"hisobpro-test-keys-{Guid.NewGuid():N}");
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private string _connectionString = string.Empty;

    public async Task InitializeAsync()
    {
        _connectionString = new SqlConnectionStringBuilder
        {
            DataSource = @"(localdb)\MSSQLLocalDB",
            InitialCatalog = _databaseName,
            IntegratedSecurity = true,
            MultipleActiveResultSets = true,
            TrustServerCertificate = true
        }.ConnectionString;

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Development);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                services.RemoveAll<DbContextOptions>();
                services.RemoveAll<ApplicationDbContext>();
                services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(_connectionString));
                services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(_keysDirectory));
            });
        });
        _client = _factory.CreateClient();

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(_databaseName, db.Database.GetDbConnection().Database);
        await db.Database.MigrateAsync();
    }

    [Fact]
    public async Task Registration_PosSale_ExpenseAndTenantIsolation_WorkEndToEnd()
    {
        const string ownerEmail = "owner@hisobpro-test.invalid";
        const string secondEmail = "outsider@hisobpro-test.invalid";
        const string password = "HisobPro-Test-987!";

        using var anonymous = _factory.CreateClient();
        foreach (var page in new[] { "/finance", "/pos", "/inventory" })
            Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync(page)).StatusCode);

        await RegisterAndConfirmAsync(_client, ownerEmail, password);
        var login = await _client.PostAsJsonAsync("/api/auth/login?useCookies=true", new { email = ownerEmail, password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var businessResponse = await _client.PostAsJsonAsync("/api/businesses", new { name = "Integration Shop", currencyCode = "TJS" });
        Assert.Equal(HttpStatusCode.Created, businessResponse.StatusCode);
        var business = await businessResponse.Content.ReadFromJsonAsync<JsonElement>();
        var businessId = business.GetProperty("id").GetGuid();
        var branchId = business.GetProperty("mainBranchId").GetGuid();
        var anonymousSummary = await anonymous.GetAsync($"/api/businesses/{businessId}/finance/summary");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousSummary.StatusCode);

        var productResponse = await _client.PostAsJsonAsync($"/api/businesses/{businessId}/products", new
        {
            name = "Test item", sku = "TEST-001", purchasePrice = 12m, salePrice = 25m,
            initialBranchId = branchId, initialStockQuantity = 5m
        });
        Assert.Equal(HttpStatusCode.Created, productResponse.StatusCode);
        var product = await productResponse.Content.ReadFromJsonAsync<JsonElement>();
        var productId = product.GetProperty("id").GetGuid();

        const string idempotencyKey = "integration-sale-1";
        using var saleRequest = new HttpRequestMessage(HttpMethod.Post,
            $"/api/businesses/{businessId}/branches/{branchId}/sales")
        {
            Content = JsonContent.Create(new
            {
                discount = 0m, paymentMethod = "Cash", paymentAmount = 50m,
                items = new[] { new { productId, quantity = 2m } }
            })
        };
        saleRequest.Headers.Add("Idempotency-Key", idempotencyKey);
        var saleResponse = await _client.SendAsync(saleRequest);
        Assert.Equal(HttpStatusCode.Created, saleResponse.StatusCode);
        var sale = await saleResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(50m, sale.GetProperty("total").GetDecimal());

        using var replayRequest = new HttpRequestMessage(HttpMethod.Post,
            $"/api/businesses/{businessId}/branches/{branchId}/sales")
        {
            Content = JsonContent.Create(new
            {
                discount = 0m, paymentMethod = "Cash", paymentAmount = 50m,
                items = new[] { new { productId, quantity = 2m } }
            })
        };
        replayRequest.Headers.Add("Idempotency-Key", idempotencyKey);
        var replayResponse = await _client.SendAsync(replayRequest);
        Assert.Equal(HttpStatusCode.OK, replayResponse.StatusCode);
        Assert.True((await replayResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("replayed").GetBoolean());

        using var insufficientStockRequest = new HttpRequestMessage(HttpMethod.Post,
            $"/api/businesses/{businessId}/branches/{branchId}/sales")
        {
            Content = JsonContent.Create(new
            {
                discount = 0m, paymentMethod = "Cash", paymentAmount = 100m,
                items = new[] { new { productId, quantity = 4m } }
            })
        };
        insufficientStockRequest.Headers.Add("Idempotency-Key", "integration-sale-insufficient-stock");
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(insufficientStockRequest)).StatusCode);

        var inventoryResponse = await _client.GetAsync($"/api/businesses/{businessId}/branches/{branchId}/inventory");
        Assert.Equal(HttpStatusCode.OK, inventoryResponse.StatusCode);
        var inventory = await inventoryResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(3m, inventory.EnumerateArray().Single(x => x.GetProperty("productId").GetGuid() == productId)
            .GetProperty("quantity").GetDecimal());

        var today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
        var expenseResponse = await _client.PostAsJsonAsync($"/api/businesses/{businessId}/finance/expenses", new
        {
            branchId, category = "Rent", description = "Test branch rent", amount = 12.50m, expenseDate = today
        });
        Assert.Equal(HttpStatusCode.Created, expenseResponse.StatusCode);
        var expense = await expenseResponse.Content.ReadFromJsonAsync<JsonElement>();
        var expenseId = expense.GetProperty("id").GetGuid();

        var summaryPath = $"/api/businesses/{businessId}/finance/summary?from={today}&to={today}&branchId={branchId}";
        var summaryResponse = await _client.GetAsync(summaryPath);
        Assert.Equal(HttpStatusCode.OK, summaryResponse.StatusCode);
        var summary = await summaryResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(50m, summary.GetProperty("salesRevenue").GetDecimal());
        Assert.Equal(12.50m, summary.GetProperty("recordedExpenses").GetDecimal());
        Assert.Equal(37.50m, summary.GetProperty("operatingResultBeforeCostOfGoodsAndTax").GetDecimal());

        var voidResponse = await _client.PostAsync($"/api/businesses/{businessId}/finance/expenses/{expenseId}/void", null);
        Assert.Equal(HttpStatusCode.OK, voidResponse.StatusCode);
        summaryResponse = await _client.GetAsync(summaryPath);
        summary = await summaryResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0m, summary.GetProperty("recordedExpenses").GetDecimal());
        Assert.Equal(50m, summary.GetProperty("operatingResultBeforeCostOfGoodsAndTax").GetDecimal());

        using var outsider = _factory.CreateClient();
        await RegisterAndConfirmAsync(outsider, secondEmail, password);
        var outsiderLogin = await outsider.PostAsJsonAsync("/api/auth/login?useCookies=true", new { email = secondEmail, password });
        Assert.Equal(HttpStatusCode.OK, outsiderLogin.StatusCode);
        var hiddenBusinesses = await outsider.GetFromJsonAsync<JsonElement>("/api/businesses");
        Assert.Empty(hiddenBusinesses.EnumerateArray());
        var forbidden = await outsider.GetAsync(summaryPath);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    private async Task RegisterAndConfirmAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new { email, password });
        Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.NoContent,
            $"Registration failed with {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");

        await using var scope = _factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(email);
        Assert.NotNull(user);
        user!.EmailConfirmed = true;
        var update = await users.UpdateAsync(user);
        Assert.True(update.Succeeded, string.Join("; ", update.Errors.Select(x => x.Description)));
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        _factory?.Dispose();

        await using var connection = new SqlConnection(new SqlConnectionStringBuilder(_connectionString)
        {
            InitialCatalog = "master"
        }.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"IF DB_ID(N'{_databaseName}') IS NOT NULL BEGIN ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_databaseName}]; END;";
        command.CommandType = CommandType.Text;
        await command.ExecuteNonQueryAsync();

        var tempRoot = Path.GetFullPath(Path.GetTempPath());
        var keysPath = Path.GetFullPath(_keysDirectory);
        if (!keysPath.StartsWith(tempRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Refusing to remove a test key directory outside the temp root.");
        if (Directory.Exists(keysPath)) Directory.Delete(keysPath, recursive: true);
    }
}
