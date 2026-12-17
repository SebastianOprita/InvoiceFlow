using FluentAssertions;
using InvoiceFlow.BuildingBlocks.Authorization;
using InvoiceFlow.Identity.Api.IntegrationTests.BaseTests;
using InvoiceFlow.Identity.Application;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace InvoiceFlow.Identity.Api.IntegrationTests;

[Collection(RolesApiCollection.Name)]
public sealed class TenantContextControllerTests : IAsyncLifetime
{
    private readonly IdentityApiFactory _factory;
    private readonly TestClient _client;
    private const SystemPermissions TenantPermissions = SystemPermissions.None;

    public TenantContextControllerTests(IdentityApiFactory factory)
    {
        _factory = factory;
        _client = new TestClient(factory);
    }

    public async ValueTask InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private string GetUrl(Guid tenantId) => $"/api/{tenantId}/tenantContext";

    private string GetAccessToken(Guid? tenantId = null) => TestJwtTokenFactory.CreateAccessToken(
        tenantId ?? _factory.Tenant.Id,
        TenantPermissions,
        _factory.JwtSettings);

    [Fact]
    public async Task Get_WhenTenantExists_ShouldReturnTenantContext()
    {
        var response = await _client.SendAsync(
            HttpMethod.Get,
            GetUrl(_factory.Tenant.Id),
            GetAccessToken(),
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var context = await response.Content.ReadFromJsonAsync<GetTenantContextQueryResponse>(
            TestContext.Current.CancellationToken);
        context.Should().BeEquivalentTo(new GetTenantContextQueryResponse(
            _factory.Tenant.Id,
            "Europe/Bucharest"));
    }

    [Fact]
    public async Task Get_WhenTenantDoesNotExist_ShouldReturnNotFound()
    {
        var missingTenantId = Guid.CreateVersion7();
        var response = await _client.SendAsync(
            HttpMethod.Get,
            GetUrl(missingTenantId),
            GetAccessToken(missingTenantId),
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Get_WhenTokenIsMissing_ShouldReturnUnauthorized()
    {
        var response = await _client.SendAsync(
            HttpMethod.Get,
            GetUrl(_factory.Tenant.Id),
            null,
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}

