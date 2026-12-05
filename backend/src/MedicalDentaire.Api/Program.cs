using MedicalDentaire.Api.Endpoints;
using MedicalDentaire.Api.Hosting;
using MedicalDentaire.Application;
using MedicalDentaire.Infrastructure;
using Scalar.AspNetCore;
using Serilog;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    Setup.ThrowIfMisconfigured(builder.Configuration);

    // Integration tests start several hosts in parallel in one process: each would freeze the shared static
    // bootstrap logger and the second one fails ("logger is already frozen"). They keep it untouched instead.
    var preserveStaticLogger = builder.Configuration.GetValue<bool>("Serilog:PreserveStaticLogger");
    builder.Services.AddSerilog((services, logger) => Setup.ConfigureSerilog(logger, builder.Configuration, services),
        preserveStaticLogger: preserveStaticLogger);
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddBackgroundWorkers();
    builder.Services.AddApiServices(builder.Configuration);

    var app = builder.Build();

    app.UseForwardedHeaders();
    app.UseExceptionHandler();
    app.UseStatusCodePages();
    app.UseSerilogRequestLogging();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseMiddleware<MedicalDentaire.Api.Hosting.TenantDomainGuard>();
    app.UseAuthorization();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference();
    }

    app.MapHealthChecks("/health").AllowAnonymous();
    var api = app.MapGroup("/api");
    api.MapModules();

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "API terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

/// <summary>Entry point marker for WebApplicationFactory in integration tests.</summary>
public partial class Program;
