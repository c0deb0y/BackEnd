using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using StudentServices.Api.Data;

namespace StudentServices.Api.IntegrationTests;

internal sealed class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureLogging(logging => logging.SetMinimumLevel(LogLevel.Warning));
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TestDatabase>();
            // Keep the real PostgreSQL context and services; enlist every scope in the test transaction.
            services.RemoveAll<StudentDbContext>();
            services.AddScoped(provider => provider.GetRequiredService<TestDatabase>().CreateContext());
        });
    }
}
