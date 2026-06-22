using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Events;

namespace ProductApi.Infrastructure.Logging;

/// <summary>
/// Centralizes Serilog setup so Program.cs stays declarative. Logs structured
/// JSON to the console (friendly for container log collectors) plus a rolling
/// file for local debugging.
/// </summary>
public static class LoggingConfiguration
{
    /// <summary>
    /// Applies this project's Serilog conventions onto an existing
    /// LoggerConfiguration instance. Matches the signature UseSerilog's
    /// configurator delegate expects: configure in place, don't return a
    /// brand new LoggerConfiguration.
    /// </summary>
    public static LoggerConfiguration Apply(LoggerConfiguration loggerConfiguration, IConfiguration configuration)
    {
        return loggerConfiguration
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", "ProductApi")
            .WriteTo.Console()
            .WriteTo.File(
                path: "logs/log-.txt",
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14)
            .ReadFrom.Configuration(configuration);
    }
}
