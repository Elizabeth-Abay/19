using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Capstone.Tests.Infrastructure;

namespace Capstone.Tests.CrossAccountIsolation;

[Collection("RegressionSuite")]
[TestCaseOrderer("Capstone.Tests.Infrastructure.AlphabeticalOrderer", "Capstone.Tests")]
public sealed class CrossAccountAuthorizationTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task Test_04_1_SecondCustomerAccessingFirstCustomerOrderReturns403RatherThan200()
    {
        // Ensure Customer A has an order ID even if this test class runs standalone
        if (string.IsNullOrWhiteSpace(fixture.CustomerAOrderId))
        {
            using var createReq = fixture.CreateAuthorizedRequest(
                HttpMethod.Post,
                "api/orders",
                fixture.CustomerAToken,
                new { itemName = $"Isolation Check {Guid.NewGuid():N}", quantity = 1, totalAmount = 25.00m });

            using var createRes = await fixture.Client.SendAsync(createReq);
            Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);

            var created = await createRes.Content.ReadFromJsonAsync<JsonElement>();
            fixture.CustomerAOrderId = created.TryGetProperty("id", out var idProp)
                ? idProp.ToString()
                : created.GetProperty("orderId").ToString();
        }

        // Owner reads own order -> 200 OK
        using var ownerReq = fixture.CreateAuthorizedRequest(
            HttpMethod.Get,
            $"api/orders/{fixture.CustomerAOrderId}",
            fixture.CustomerAToken);
        using var ownerRes = await fixture.Client.SendAsync(ownerReq);
        Assert.Equal(HttpStatusCode.OK, ownerRes.StatusCode);

        // Second customer attempts to read first customer's order -> must be 403 Forbidden (never 200)
        using var crossAccountReq = fixture.CreateAuthorizedRequest(
            HttpMethod.Get,
            $"api/orders/{fixture.CustomerAOrderId}",
            fixture.CustomerBToken);
        using var crossAccountRes = await fixture.Client.SendAsync(crossAccountReq);

        Assert.Equal(HttpStatusCode.Forbidden, crossAccountRes.StatusCode);
    }
}
