using Authorization.Infrastructure;
using Expense.Shared.Consts.Caching;
using ExpenseReport.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Expense.Api.Tests.Infrastructure;

/// <summary>
/// WebApplicationFactory that replaces SQL Server with SQLite (temp-file database),
/// swaps JwtBearer auth with a test scheme, and seeds a valid session in IMemoryCache.
/// A single SqliteConnection per database is kept open so EF Core reuses it across
/// all scoped DbContext instances — preventing in-memory data loss between requests.
/// </summary>
public sealed class ExpenseApiFactory : WebApplicationFactory<Program>
{
    private const string TestSessionId = "test-session-id";

    // Temp-file SQLite databases — unique per factory instance.
    private readonly string _authDbPath = Path.Combine(Path.GetTempPath(), $"auth-test-{Guid.NewGuid():N}.db");
    private readonly string _expenseDbPath = Path.Combine(Path.GetTempPath(), $"expense-test-{Guid.NewGuid():N}.db");

    // Keep one connection open per database so the file is not deleted between requests.
    private readonly Lazy<SqliteConnection> _authConnection;
    private readonly Lazy<SqliteConnection> _expenseConnection;

    public ExpenseApiFactory()
    {
        _authConnection = new Lazy<SqliteConnection>(() =>
        {
            var conn = new SqliteConnection($"Data Source={_authDbPath}");
            conn.Open();
            return conn;
        });

        _expenseConnection = new Lazy<SqliteConnection>(() =>
        {
            var conn = new SqliteConnection($"Data Source={_expenseDbPath}");
            conn.Open();
            return conn;
        });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Provide a syntactically valid fake connection string so MassTransit's
        // configuration parser does not throw at startup.
        builder.ConfigureAppConfiguration(config =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AzureServiceBus:ConnectionString"] =
                    "Endpoint=sb://test.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=dGVzdA==",
            });
        });

        builder.ConfigureTestServices(services =>
        {
            // ── Auth: replace JwtBearer with a test scheme that always authenticates ──
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

            // ── Authorization: add permissive handler so scope checks always pass ──
            services.AddScoped<IAuthorizationHandler, PermissiveScopeAuthorizationHandler>();

            // ── DbContexts: replace SQL Server with SQLite file-based databases ──
            // Also remove ISaveChangesInterceptor registrations: EF Core 8 auto-discovers
            // them from the DI container and the OutboxMessagesInterceptor causes issues
            // in a test context where there is no Azure Service Bus consumer.
            var interceptorDescriptors = services
                .Where(d => d.ServiceType == typeof(ISaveChangesInterceptor))
                .ToList();
            foreach (var d in interceptorDescriptors)
            {
                services.Remove(d);
            }

            ReplaceDbContext<AuthorizationContext>(services, () => _authConnection.Value);
            ReplaceDbContext<ExpenseReportContext>(services, () => _expenseConnection.Value);

            // ── MassTransit: remove hosted service to prevent Azure Service Bus
            //    connection attempts — tests do not exercise async messaging ──
            var massTransitHosted = services
                .Where(d => d.ServiceType == typeof(IHostedService)
                    && d.ImplementationType?.Assembly.GetName().Name?.StartsWith("MassTransit") == true)
                .ToList();
            foreach (var descriptor in massTransitHosted)
            {
                services.Remove(descriptor);
            }
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        // Seed test session so SessionValidationMiddleware passes for all requests
        var cache = host.Services.GetRequiredService<IMemoryCache>();
        cache.Set(
            $"{CacheKey.SessionPrefix}{TestSessionId}",
            TestSessionId,
            new MemoryCacheEntryOptions { SlidingExpiration = TimeSpan.FromHours(1) });

        return host;
    }

    /// <summary>
    /// Returns an HttpClient pre-configured with Bearer token and X-Session-Id headers
    /// so every request passes both JWT authentication and session validation.
    /// </summary>
    public HttpClient CreateAuthenticatedClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-Session-Id", TestSessionId);
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "test-token");
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_authConnection.IsValueCreated)
            {
                _authConnection.Value.Dispose();
            }

            if (_expenseConnection.IsValueCreated)
            {
                _expenseConnection.Value.Dispose();
            }

            TryDelete(_authDbPath);
            TryDelete(_expenseDbPath);
        }

        base.Dispose(disposing);
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch
        { /* best-effort */
        }
    }

    private static void ReplaceDbContext<TContext>(
        IServiceCollection services,
        Func<SqliteConnection> connectionFactory)
        where TContext : DbContext
    {
        // Remove both the options descriptor and the context descriptor so the original
        // SQL Server factory is fully replaced — removing only DbContextOptions<TContext>
        // leaves the context's factory lambda still pointing at the SQL Server registration.
        var toRemove = services
            .Where(d => d.ServiceType == typeof(DbContextOptions<TContext>)
                     || d.ServiceType == typeof(TContext))
            .ToList();

        foreach (var descriptor in toRemove)
        {
            services.Remove(descriptor);
        }

        services.AddDbContext<TContext>((sp, options) =>
            options.UseSqlite(connectionFactory()));
    }
}
