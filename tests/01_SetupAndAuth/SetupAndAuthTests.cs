using System.Net;
using Capstone.Tests.Infrastructure;

namespace Capstone.Tests.SetupAndAuth;

[Collection("RegressionSuite")]
[TestCaseOrderer("Capstone.Tests.Infrastructure.AlphabeticalOrderer", "Capstone.Tests")]
public sealed class SetupAndAuthTests(ApiTestFixture fixture)
{
    [Fact]
    public void Test_01_1_SetupRegisteredPrimaryCustomerAndCapturedToken()
    {
        Assert.False(string.IsNullOrWhiteSpace(fixture.CustomerAEmail));
        Assert.False(string.IsNullOrWhiteSpace(fixture.CustomerAToken));
    }

    [Fact]
    public void Test_01_2_SetupRegisteredSecondaryCustomerAndCapturedToken()
    {
        Assert.False(string.IsNullOrWhiteSpace(fixture.CustomerBEmail));
        Assert.False(string.IsNullOrWhiteSpace(fixture.CustomerBToken));
    }

    [Fact]
    public async Task Test_01_3_UnauthenticatedRequestReturns401()
    {
        using var response = await fixture.Client.GetAsync("api/orders");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
