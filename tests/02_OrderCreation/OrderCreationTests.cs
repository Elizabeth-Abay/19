using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Capstone.Tests.Infrastructure;

namespace Capstone.Tests.OrderCreation;

[Collection("RegressionSuite")]
[TestCaseOrderer("Capstone.Tests.Infrastructure.AlphabeticalOrderer", "Capstone.Tests")]
public sealed class OrderCreationTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task Test_02_1_CreateOrderForPrimaryCustomerReturns201()
    {
        var payload = new
        {
            itemName = $"Regression Item {Guid.NewGuid():N}",
            quantity = 2,
            totalAmount = 49.99m
        };

        using var request = fixture.CreateAuthorizedRequest(HttpMethod.Post, "api/orders", fixture.CustomerAToken, payload);
        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        string? orderId = null;

        if (body.TryGetProperty("id", out var idProp))
            orderId = idProp.ToString();
        else if (body.TryGetProperty("orderId", out var orderIdProp))
            orderId = orderIdProp.ToString();

        Assert.False(string.IsNullOrWhiteSpace(orderId));
        fixture.CustomerAOrderId = orderId!;
    }

    [Fact]
    public async Task Test_02_2_CreateOrderWithInvalidPayloadReturns400()
    {
        var invalidPayload = new
        {
            itemName = "",
            quantity = -5,
            totalAmount = -10.00m
        };

        using var request = fixture.CreateAuthorizedRequest(HttpMethod.Post, "api/orders", fixture.CustomerAToken, invalidPayload);
        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
