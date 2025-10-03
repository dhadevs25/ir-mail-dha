using Serilog;
using Serilog.Events;

namespace IrMailSystem.Api.Extensions;

public static class SerilogConfigurator
{
    public static void ConfigureSerilogFromSettings(this WebApplicationBuilder builder)
    {
        // Use settings from configuration if present, otherwise fall back to defaults
        var cfg = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            // Ensure the Host lifetime logs (which include the "Now listening on" lines) are visible
            .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
            .Enrich.FromLogContext()
            .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} (Source: {CallerFile}:{CallerLine}){NewLine}{Properties}{NewLine}");

        // If appsettings contains Serilog:WriteTo:File configuration this will be picked up
        // but we also add a sensible file sink as a default
        cfg.WriteTo.File("logs\\api-.log", rollingInterval: RollingInterval.Day, outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] {Message:lj} (Source: {CallerFile}:{CallerLine}){NewLine}{Properties}{NewLine}");

        Log.Logger = cfg.CreateLogger();
    }
}
