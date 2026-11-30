using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace tracing_test_service;

public static class OpenTelemetryExtensions
{
    private static readonly Uri PipeOtlpEndpoint = new("https://fiit-backend-telemetry.duckdns.org:4317");

    public static OpenTelemetryBuilder AddOtelTracing(this OpenTelemetryBuilder openTelemetryBuilder) => openTelemetryBuilder
        .WithTracing(tracing =>
        {
            tracing
                .AddAspNetCoreInstrumentation()
                .AddConsoleExporter()
                .AddOtlpExporter(otlp =>
                {
                    otlp.Endpoint = new Uri("http://localhost:4318/v1/traces");
                    otlp.Protocol = OtlpExportProtocol.HttpProtobuf;
                    otlp.ExportProcessorType = ExportProcessorType.Simple;
                })
                .AddOtlpExporter(pipeOtlp =>
                {
                    pipeOtlp.Endpoint = PipeOtlpEndpoint;
                    pipeOtlp.Protocol = OtlpExportProtocol.Grpc;
                    pipeOtlp.ExportProcessorType = ExportProcessorType.Simple;
                })
                .ConfigureResource(rb =>
                {
                    var name = typeof(Program).Assembly.GetName();
                    rb.AddService(
                        serviceName: "ke-conf-otel-mc-example-service",
                        serviceVersion: name.Version!.ToString(),
                        autoGenerateServiceInstanceId: true);
                    rb.AddEnvironmentVariableDetector();
                })
                .AddSource("tracing_test_service")
                .AddHttpClientInstrumentation();
        })
        .WithMetrics(metrics =>
        {
            metrics
                .AddMeter("tracing_test_service")
                .AddOtlpExporter(m =>
                {
                    m.Endpoint = PipeOtlpEndpoint;
                    m.Protocol = OtlpExportProtocol.Grpc;
                    m.ExportProcessorType = ExportProcessorType.Simple;
                });
        })
        .WithLogging(logs =>
        {
            logs
                .AddOtlpExporter(l =>
                {
                    l.Endpoint = PipeOtlpEndpoint;
                    l.Protocol = OtlpExportProtocol.Grpc;
                    l.ExportProcessorType = ExportProcessorType.Simple;
                });
        });
}