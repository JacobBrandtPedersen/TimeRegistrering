using Microsoft.EntityFrameworkCore;
using TimeKiosk.Api.Dtos;
using TimeKiosk.Api.Persistence;
using TimeKiosk.Application.Interfaces;
using TimeKiosk.Application.UseCases.TimeTracking;
using TimeKiosk.Domain.Entities;
using TimeKiosk.Domain.Exceptions;
using TimeKiosk.Infrastructure.Export;
using TimeKiosk.Infrastructure.Persistence;
using TimeKiosk.Infrastructure.Repositories;


var builder = WebApplication.CreateBuilder(args);
// builder.Services.AddSingleton<ITimeSegmentRepository, InMemoryTimeSegmentRepository>();
builder.Services.AddDbContext<TimeKioskDbContext>(opt =>
    opt.UseSqlite("Data Source=timekiosk.db"));

builder.Services.AddScoped<ITimeSegmentRepository, TimeSegmentRepository>();
builder.Services.AddScoped<TimeTrackingService>();
builder.Services.AddScoped<TimeTrackingService>();
builder.Services.AddScoped<ITimePostingRepository, TimePostingRepository>();
builder.Services.AddScoped<ITimePostingExporter, ExcelTimePostingExporter>();
builder.Services.AddHostedService<TimePostingExportWorker>();

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

//////// skal slettes

app.MapGet("/debug-db", async (TimeKioskDbContext db) =>
{
    var total = await db.TimePostings.CountAsync();

    var latest = await db.TimePostings
        .OrderByDescending(x => x.CreatedUtc)
        .Take(10)
        .Select(x => new
        {
            x.Id,
            x.Status,
            x.Attempts,
            x.LastError,
            x.CreatedUtc
        })
        .ToListAsync();

    return new { total, latest };
});

app.MapPost("/debug-create", async (ITimePostingRepository repo) =>
{
    var posting = new TimePosting(
        employeeNo: "E1",
        prodOrderNo: "PO1",
        operationNo: "OP1",
        fromUtc: DateTime.UtcNow.AddMinutes(-30),
        toUtc: DateTime.UtcNow,
        minutes: 30
    );

    await repo.AddAsync(posting, CancellationToken.None);
    return Results.Ok(new { posting.Id, posting.Status });
});


////////


app.MapPost("/time/start", async (StartRequest req, TimeTrackingService svc, CancellationToken ct) =>
{
    try
    {
        var seg = await svc.StartWorkAsync(req.EmployeeNo, req.ProdOrderNo, req.OperationNo, DateTime.UtcNow, ct);
        return Results.Ok(new { seg.Id, seg.EmployeeNo, seg.ProdOrderNo, seg.OperationNo, seg.StartUtc, seg.Type, seg.Status });
    }
    catch (DomainRuleException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/time/pause", async (EmployeeRequest req, TimeTrackingService svc, CancellationToken ct) =>
{
    try
    {
        await svc.PauseAsync(req.EmployeeNo, DateTime.UtcNow, ct);
        return Results.Ok();
    }
    catch (DomainRuleException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/time/resume", async (EmployeeRequest req, TimeTrackingService svc, CancellationToken ct) =>
{
    try
    {
        await svc.ResumeAsync(req.EmployeeNo, DateTime.UtcNow, ct);
        return Results.Ok();
    }
    catch (DomainRuleException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/time/stop", async (EmployeeRequest req, TimeTrackingService svc, CancellationToken ct) =>
{
    try
    {
        await svc.StopAsync(req.EmployeeNo, DateTime.UtcNow, ct);
        return Results.Ok();
    }
    catch (DomainRuleException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/time/switch", async (SwitchRequest req, TimeTrackingService svc, CancellationToken ct) =>
{
    try
    {
        var seg = await svc.SwitchAsync(req.EmployeeNo, req.ProdOrderNo, req.OperationNo, DateTime.UtcNow, ct);
        return Results.Ok(new { seg.Id, seg.EmployeeNo, seg.ProdOrderNo, seg.OperationNo, seg.StartUtc, seg.Type, seg.Status });
    }
    catch (DomainRuleException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});
app.MapGet("/time/status/{employeeNo}", async (string employeeNo, ITimeSegmentRepository repo, CancellationToken ct) =>
{
    var active = await repo.GetActiveSegmentAsync(employeeNo, ct);
    if (active is null) return Results.Ok(new { employeeNo, active = false });

    return Results.Ok(new
    {
        employeeNo,
        active = true,
        active.Type,
        active.Status,
        active.ProdOrderNo,
        active.OperationNo,
        active.StartUtc
    });
});

app.MapGet("/time/segments/{employeeNo}", async (
    string employeeNo,
    DateTime? fromUtc,
    DateTime? toUtc,
    ITimeSegmentRepository repo,
    CancellationToken ct) =>
{
    var from = fromUtc ?? DateTime.UtcNow.Date;
    var to = toUtc ?? DateTime.UtcNow;

    var segments = await repo.GetSegmentsAsync(employeeNo, from, to, ct);

    var result = segments.Select(s => new
    {
        s.Id,
        s.Type,
        s.Status,
        s.ProdOrderNo,
        s.OperationNo,
        s.StartUtc,
        s.EndUtc
    });

    return Results.Ok(result);
});



// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
