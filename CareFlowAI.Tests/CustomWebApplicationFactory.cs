using CareFlowAI.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CareFlowAI.Tests;

/// <summary>
/// Spins up the real ASP.NET Core pipeline against an isolated temp SQLite file.
/// One factory instance = one temp DB file = full isolation per test class.
/// </summary>
public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>, IDisposable
{
    public string DbPath { get; } =
        Path.Combine(Path.GetTempPath(), $"careflow_test_{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Remove the singleton DbConnectionFactory registered in Program.cs.
            services.RemoveAll<DbConnectionFactory>();

            // Re-register it pointing at the isolated temp SQLite file.
            var testConnectionString = $"Data Source={DbPath}";
            services.AddSingleton(new DbConnectionFactory(testConnectionString));

            // DatabaseInitializer is a singleton that depends on DbConnectionFactory.
            // We need to replace it too so it uses the new factory.
            services.RemoveAll<DatabaseInitializer>();
            services.AddSingleton<DatabaseInitializer>();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && File.Exists(DbPath))
        {
            try { File.Delete(DbPath); }
            catch { /* best-effort cleanup */ }
        }
    }
}
