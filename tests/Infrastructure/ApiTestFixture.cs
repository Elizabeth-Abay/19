using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace Capstone.Tests.Infrastructure;

public sealed class ApiTestFixture : IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public HttpClient Client { get; private set; } = default!;
    public string BaseUrl { get; private set; } = string.Empty;

    public string CustomerAEmail { get; private set; } = string.Empty;
    public string CustomerAToken { get; private set; } = string.Empty;
    public string CustomerBEmail { get; private set; } = string.Empty;
    public string CustomerBToken { get; private set; } = string.Empty;
    public string CustomerAOrderId { get; set; } = string.Empty;

    public async Task InitializeAsync()
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.test.json", optional: false)
            .AddEnvironmentVariables(prefix: "CAPSTONE_TEST_")
            .Build();

        BaseUrl = config["ApiRegression:BaseUrl"]
            ?? throw new InvalidOperationException("ApiRegression:BaseUrl must be configured.");

        Client = new HttpClient
        {
            BaseAddress = new Uri(BaseUrl.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(15)
        };

        var configuredPassword = config["ApiRegression:CustomerPassword"];

        // 01.1 Register & authenticate unique Customer A (passes twice in a row with no DB cleanup)
        var suffixA = $"{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}_{Guid.NewGuid():N}";
        CustomerAEmail = $"customer_a_{suffixA}@example.test";
        var passwordA = string.IsNullOrWhiteSpace(configuredPassword)
            ? $"P@ssw0rd_{suffixA[..12]}!"
            : configuredPassword;

        CustomerAToken = await RegisterAndLoginAsync(CustomerAEmail, passwordA, "Primary Regression Customer");

        // 01.2 Register & authenticate unique Customer B for cross-account 403 isolation checks
        var suffixB = $"{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}_{Guid.NewGuid():N}";
        CustomerBEmail = $"customer_b_{suffixB}@example.test";
        var passwordB = string.IsNullOrWhiteSpace(configuredPassword)
            ? $"P@ssw0rd_{suffixB[..12]}!"
            : configuredPassword;

        CustomerBToken = await RegisterAndLoginAsync(CustomerBEmail, passwordB, "Secondary Isolation Customer");
    }

    public HttpRequestMessage CreateAuthorizedRequest(HttpMethod method, string relativeUri, string token, object? body = null)
    {
        var request = new HttpRequestMessage(method, relativeUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonOptions);
        }
        return request;
    }

    private async Task<string> RegisterAndLoginAsync(string email, string password, string fullName)
    {
        using var registerRes = await Client.PostAsJsonAsync(
            "api/auth/register",
            new { email, password, fullName },
            JsonOptions);

        if ((int)registerRes.StatusCode != 201)
        {
            var err = await registerRes.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Setup registration failed ({(int)registerRes.StatusCode}): {err}");
        }

        var regJson = await registerRes.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        if (TryExtractToken(regJson, out var tokenFromRegister))
        {
            return tokenFromRegister;
        }

        using var loginRes = await Client.PostAsJsonAsync(
            "api/auth/login",
            new { email, password },
            JsonOptions);

        if ((int)loginRes.StatusCode != 200)
        {
            var err = await loginRes.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Setup login failed ({(int)loginRes.StatusCode}): {err}");
        }

        var loginJson = await loginRes.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        if (TryExtractToken(loginJson, out var tokenFromLogin))
        {
            return tokenFromLogin;
        }

        throw new InvalidOperationException("Auth response did not contain a 'token' or 'accessToken' property.");
    }

    private static bool TryExtractToken(JsonElement json, out string token)
    {
        token = string.Empty;
        if (json.ValueKind != JsonValueKind.Object) return false;

        if (json.TryGetProperty("token", out var t) && t.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(t.GetString()))
        {
            token = t.GetString()!;
            return true;
        }

        if (json.TryGetProperty("accessToken", out var at) && at.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(at.GetString()))
        {
            token = at.GetString()!;
            return true;
        }

        return false;
    }

    public Task DisposeAsync()
    {
        Client.Dispose();
        return Task.CompletedTask;
    }
}

[CollectionDefinition("RegressionSuite")]
public sealed class RegressionSuiteCollection : ICollectionFixture<ApiTestFixture>
{
}
