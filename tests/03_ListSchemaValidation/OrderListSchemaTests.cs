using System.Net;
using System.Text.Json.Nodes;
using Capstone.Tests.Infrastructure;
using Json.Schema;

namespace Capstone.Tests.ListSchemaValidation;

[Collection("RegressionSuite")]
[TestCaseOrderer("Capstone.Tests.Infrastructure.AlphabeticalOrderer", "Capstone.Tests")]
public sealed class OrderListSchemaTests(ApiTestFixture fixture)
{
    // Strict JSON Schema enforcing additionalProperties: false on list items
    private static readonly JsonSchema OrderListSchema = new JsonSchemaBuilder()
        .Type(SchemaValueType.Array)
        .Items(new JsonSchemaBuilder()
            .Type(SchemaValueType.Object)
            .Properties(
                ("id", new JsonSchemaBuilder().Type(SchemaValueType.String | SchemaValueType.Integer)),
                ("itemName", new JsonSchemaBuilder().Type(SchemaValueType.String)),
                ("quantity", new JsonSchemaBuilder().Type(SchemaValueType.Integer)),
                ("totalAmount", new JsonSchemaBuilder().Type(SchemaValueType.Number)),
                ("status", new JsonSchemaBuilder().Type(SchemaValueType.String)),
                ("createdAtUtc", new JsonSchemaBuilder().Type(SchemaValueType.String))
            )
            .Required("id", "itemName", "quantity", "totalAmount", "status", "createdAtUtc")
            .AdditionalProperties(false)
        );

    [Fact]
    public async Task Test_03_1_ListOrdersMatchesStrictSchemaWithAdditionalPropertiesFalse()
    {
        using var request = fixture.CreateAuthorizedRequest(HttpMethod.Get, "api/orders", fixture.CustomerAToken);
        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var rawJson = await response.Content.ReadAsStringAsync();
        var jsonNode = JsonNode.Parse(rawJson);
        Assert.NotNull(jsonNode);

        var validationResult = OrderListSchema.Evaluate(jsonNode, new EvaluationOptions
        {
            OutputFormat = OutputFormat.List
        });

        Assert.True(
            validationResult.IsValid,
            $"List endpoint failed strict JSON Schema validation (additionalProperties: false): {rawJson}");
    }
}
