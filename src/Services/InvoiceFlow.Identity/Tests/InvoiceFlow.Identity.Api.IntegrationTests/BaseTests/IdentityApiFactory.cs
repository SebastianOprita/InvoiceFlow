using InvoiceFlow.BuildingBlocks.Application;
using InvoiceFlow.BuildingBlocks.Authorization;
using InvoiceFlow.Identity.Domain;
using InvoiceFlow.Identity.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Respawn;
using Respawn.Graph;
using Xunit;

namespace InvoiceFlow.Identity.Api.IntegrationTests.BaseTests;

public sealed class IdentityApiFactory
    : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly JwtSettingsTestFixture _jwtSettingsFixture;
    private readonly DatabaseTestFixture _dbFixture;
    private Respawner _respawner = null!;
    public JwtSettings JwtSettings
    {
        get
        {
            var configuration = Services
                .GetRequiredService<IConfiguration>();

            return configuration
                .GetSection("JwtSettings")
                .Get<JwtSettings>()
                ?? throw new InvalidOperationException(
                    "JwtSettings are not configured.");
        }
    }

    public IdentityApiFactory()
    {
        _jwtSettingsFixture = new JwtSettingsTestFixture();
        _dbFixture = new DatabaseTestFixture();
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(config =>
        {
            config.AddConfiguration(_jwtSettingsFixture.Configuration);
        });

        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder
            .ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<IdentityDbContext>>();

                services.AddDbContext<IdentityDbContext>(options =>
                {
                    options.UseSqlServer(_dbFixture.ConnectionString());
                });
            });
    }

    public async ValueTask InitializeAsync()
    {
        await _dbFixture.InitializeAsync();

        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        await db.Database.MigrateAsync(TestContext.Current.CancellationToken);

        await using var connection = new SqlConnection(_dbFixture.ConnectionString());
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.SqlServer,
            TablesToIgnore = new Table[] { "__EFMigrationsHistory" }
        });

        await InitializeTestDataAsync();
    }

    public async Task ResetDatabaseAsync()
    {
        await using var connection = new SqlConnection(_dbFixture.ConnectionString());

        await connection.OpenAsync(TestContext.Current.CancellationToken);

        await _respawner.ResetAsync(connection);

        await InitializeTestDataAsync();
    }

    public new async ValueTask DisposeAsync()
    {
        await _dbFixture.DisposeAsync();
        await base.DisposeAsync();
    }

    public Tenant Tenant { get; private set; } = null!;
    public User User { get; private set; } = null!;
    public PlatformUser PlatformUser { get; private set; } = null!;

    private async Task InitializeTestDataAsync()
    {
        using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var dateTimeProvider = scope.ServiceProvider.GetRequiredService<ISystemDateTimeProvider>();

        var tenant = Tenant.Create
        (
            Guid.CreateVersion7(),
            TenantName.Create("TestTenant"),
            TenantSlug.Create("test-tenant"),
            TimeZoneId.Create("Europe/Bucharest"),
            dateTimeProvider.GetUtcNow()
        );
        db.Tenants.Add(tenant);
        var user = CreateUser(tenant.Id, "user@email.com", dateTimeProvider.GetUtcNow(), TestConstants.PasswordHash);
        db.Users.Add(user);
        var platformUser = CreatePlatformUser("platformuser@email.com", dateTimeProvider.GetUtcNow(), TestConstants.PasswordHash);
        db.PlatformUsers.Add(platformUser);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        Tenant = tenant;
        User = user;
        PlatformUser = platformUser;
    }

    private static User CreateUser(Guid tenantId, string email, DateTimeOffset dateTime, string password = "Password", Guid? userId = null)
    {
        var id = userId ?? Guid.CreateVersion7();
        return User.Create
        (
            tenantId,
            id,
            UserEmail.Create(email),
            PasswordHash.Create(password),
            FirstName.Create($"FirstName"),
            LastName.Create($"LastName"),
            dateTime
        );
    }

    private static PlatformUser CreatePlatformUser(string email, DateTimeOffset dateTime, string password = "Password", Guid? userId = null)
    {
        var id = userId ?? Guid.CreateVersion7();
        return PlatformUser.Create
        (
            id,
            UserEmail.Create(email),
            PasswordHash.Create(password),
            FirstName.Create($"FirstName"),
            LastName.Create($"LastName"),
            dateTime
        );
    }

    private static Role CreateRole(Guid tenantId, string name, DateTimeOffset dateTime, SystemPermissions systemPermission = SystemPermissions.None)
    {
        var id = Guid.CreateVersion7();
        return Role.Create
        (
            tenantId,
            id,
            RoleName.Create(name),
            dateTime,
            RoleDescription.Create($"Description for {name}"),
            Permissions.Create(systemPermission.ToPermissions())
        );
    }

    internal async Task<Guid> InsertUserAsync(Guid tenantId, string email, string password = "Password", Guid? userId = null, bool? isActive = true)
    {
        using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var dateTimeProvider = scope.ServiceProvider.GetRequiredService<ISystemDateTimeProvider>();

        var user = CreateUser(tenantId, email, dateTimeProvider.GetUtcNow(), password, userId);
        if (isActive.HasValue && !isActive.Value)
        {
            user.Deactivate(dateTimeProvider.GetUtcNow());
        }
        db.Users.Add(user);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return user.Id;
    }

    internal async Task<Guid> InsertTenantAsync(string name, string slug, bool? isActive = true)
    {
        using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var dateTimeProvider = scope.ServiceProvider.GetRequiredService<ISystemDateTimeProvider>();

        var tenant = Tenant.Create
        (
            Guid.CreateVersion7(),
            TenantName.Create(name),
            TenantSlug.Create(slug),
            TimeZoneId.Create("Europe/Bucharest"),
            dateTimeProvider.GetUtcNow()
        );
        if (isActive.HasValue && !isActive.Value)
        {
            tenant.Deactivate(dateTimeProvider.GetUtcNow());
        }
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return tenant.Id;
    }

    internal async Task<Guid> InsertPlatformUserAsync(string email, string password = "Password", Guid? userId = null, bool? isActive = true)
    {
        using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var dateTimeProvider = scope.ServiceProvider.GetRequiredService<ISystemDateTimeProvider>();

        var user = CreatePlatformUser(email, dateTimeProvider.GetUtcNow(), password, userId);
        if (isActive.HasValue && !isActive.Value)
        {
            user.Deactivate(dateTimeProvider.GetUtcNow());
        }
        db.PlatformUsers.Add(user);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return user.Id;
    }

    internal async Task<Guid> InsertRoleAsync(Guid tenantId, string name, SystemPermissions systemPermission = SystemPermissions.None)
    {
        using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var dateTimeProvider = scope.ServiceProvider.GetRequiredService<ISystemDateTimeProvider>();

        var role = CreateRole(tenantId, name, dateTimeProvider.GetUtcNow(), systemPermission);
        db.Roles.Add(role);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return role.Id;
    }
}
