using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Capstone.Tests.Infrastructure;

namespace Capstone.Tests.LifecycleAndNotFound;

[Collection("RegressionSuite")]
[TestCaseOrderer("Capstone.Tests.Infrastructure.AlphabeticalOrderer", "Capstone.Tests")]
public sealed class OrderLifecycleTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task Test_05_1_UpdateDeleteAndVerify404Outcomes()
    {
        // Create dedicated order for lifecycle test so suite is order-independent and rerunnable
        using var createReq = fixture.CreateAuthorizedRequest(
            HttpMethod.Post,
            "api/orders",
            fixture.CustomerAToken,
            new { itemName = $"Lifecycle Item {Guid.NewGuid():N}", quantity = 1, totalAmount = 19.99m });

        using var createRes = await fixture.Client.SendAsync(createReq);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);

        var created = await createRes.Content.ReadFromJsonAsync<JsonElement>();
        var orderId = created.TryGetProperty("id", out var idProp)
            ? idProp.ToString()
            : created.GetProperty("orderId").ToString();

        // Update outcome -> 200 OK
        using var patchReq = fixture.CreateAuthorizedRequest(
            HttpMethod.Patch,
            $"api/orders/{orderId}",
            fixture.CustomerAToken,
            new { status = "Cancelled" });
        using var patchRes = await fixture.Client.SendAsync(patchReq);
        Assert.Equal(HttpStatusCode.OK, patchRes.StatusCode);

        // Delete outcome -> 204 No Content
        using var deleteReq = fixture.CreateAuthorizedRequest(
            HttpMethod.Delete,
            $"api/orders/{orderId}",
            fixture.CustomerAToken);
        using var deleteRes = await fixture.Client.SendAsync(deleteReq);
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        // Fetch deleted outcome -> 404 Not Found
        using var getDeletedReq = fixture.CreateAuthorizedRequest(
            HttpMethod.Get,
            $"api/orders/{orderId}",
            fixture.CustomerAToken);
        using var getDeletedRes = await fixture.Client.SendAsync(getDeletedReq);
        Assert.Equal(HttpStatusCode.NotFound, getDeletedRes.StatusCode);
    }
}
