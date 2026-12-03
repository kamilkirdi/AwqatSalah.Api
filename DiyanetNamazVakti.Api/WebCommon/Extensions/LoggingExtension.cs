using Serilog;
using Serilog.Events;

namespace DiyanetNamazVakti.Api.WebCommon.Extensions;

/// <summary>
/// Serilog varsayılan olarak kapalı. SerilogSettings:Enabled = true ile açılır; Sink = "Seq" | "File".
/// </summary>
public static class LoggingExtension
{
    public static WebApplicationBuilder AddConfiguredSerilog(this WebApplicationBuilder builder)
    {
        var settings = builder.Configuration.GetSection("SerilogSettings");
        if (!settings.GetValue<bool>("Enabled"))
            return builder;

        builder.Host.UseSerilog((context, services, configuration) =>
        {
            configuration
                .MinimumLevel.Warning()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("System", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Application", "AwqatSalah.Api");

            if (string.Equals(settings["Sink"], "File", StringComparison.OrdinalIgnoreCase))
            {
                configuration.WriteTo.File(
                    path: settings["FilePath"] ?? "logs/awqatsalah-.log",
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 30,
                    shared: true,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}");
            }
            else
            {
                configuration.WriteTo.Seq(settings["SeqServerUrl"] ?? "http://localhost:5341");
            }
        });

        return builder;
    }

    /// <summary>Serilog açıksa istek günlükleme ara katmanını ekler.</summary>
    public static WebApplication UseConfiguredSerilog(this WebApplication app)
    {
        if (app.Configuration.GetValue<bool>("SerilogSettings:Enabled"))
            app.UseMiddleware<SerilogMiddleware>();

        return app;
    }
}
