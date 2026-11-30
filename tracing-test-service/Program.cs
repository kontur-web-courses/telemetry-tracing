using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.AspNetCore.Mvc;
using tracing_test_service;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenTelemetry().AddOtelTracing();
builder.Services.AddSingleton<SomeWorker>();
builder.Services.AddSingleton(new ActivitySource("tracing_test_service"));
builder.Services.AddSingleton(new Meter("tracing_test_service"));

var app = builder.Build();

app.MapGet("/", ([FromServices] ActivitySource activitySource, [FromServices] SomeWorker worker, [FromServices] Meter meter, [FromServices] ILogger<Program> logger) =>
{
    using var activity = activitySource.StartActivity("HelloWorld");
    worker.DoSomeWork();
    activity?.SetTag("some.tag", "some.value");

    meter.CreateCounter<long>("requests").Add(1);

    logger.LogInformation("Request processed");

    return "Hello World!";
});

app.Run();