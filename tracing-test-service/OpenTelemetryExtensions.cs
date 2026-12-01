using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using tracing_test_service;

namespace tracing_test_service;

public static class OpenTelemetryExtensions
{
    public static OpenTelemetryBuilder AddOtelTelemetry(
        this OpenTelemetryBuilder openTelemetryBuilder) => openTelemetryBuilder
        .ConfigureResource(resource =>
        {
            var assembly = typeof(Program).Assembly.GetName();
            resource.AddService(
                serviceName: "tracing-test-service",
                serviceVersion: assembly.Version?.ToString() ?? "unknown",
                autoGenerateServiceInstanceId: true);
            resource.AddEnvironmentVariableDetector();
        })
        .WithTracing(tracing => tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddSource(Telemetry.SourceName)
            .AddConsoleExporter()
            .AddOtlpExporter())
        .WithMetrics(metrics => metrics
            .AddAspNetCoreInstrumentation()
            .AddMeter(Telemetry.SourceName)
            .AddOtlpExporter())
        .WithLogging(logging => logging
            .AddOtlpExporter());
}
