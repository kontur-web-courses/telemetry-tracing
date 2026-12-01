using System.Diagnostics;
using System.Diagnostics.Metrics;
using tracing_test_service;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenTelemetry().AddOtelTelemetry();
builder.Services.AddSingleton(new ActivitySource(Telemetry.SourceName));
builder.Services.AddSingleton(new Meter(Telemetry.SourceName));
builder.Services.AddSingleton(sp =>
    sp.GetRequiredService<Meter>().CreateCounter<long>("tracing_test_service.work.requests"));
builder.Services.AddSingleton<SomeWorker>();

var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.MapGet("/work", (
    ActivitySource activitySource,
    SomeWorker worker,
    Counter<long> workRequests,
    ILogger<Program> logger) =>
{
    using var activity = activitySource.StartActivity("HelloWorld");
    activity?.SetTag("work.type", "sample");
    activity?.SetTag("work.component", nameof(SomeWorker));

    worker.DoSomeWork();
    workRequests.Add(1);

    var traceId = Activity.Current?.TraceId.ToString();
    logger.LogInformation("Completed sample work. TraceId: {TraceId}", traceId);

    return Results.Ok(new { message = "Work completed", traceId });
});

app.Run();
