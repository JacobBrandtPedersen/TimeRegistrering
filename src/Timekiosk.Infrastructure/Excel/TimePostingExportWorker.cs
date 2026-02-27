using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TimeKiosk.Application.Interfaces;

namespace TimeKiosk.Infrastructure.Export;

public sealed class TimePostingExportWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TimePostingExportWorker> _logger;

    public TimePostingExportWorker(IServiceScopeFactory scopeFactory, ILogger<TimePostingExportWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();

                var repo = scope.ServiceProvider.GetRequiredService<ITimePostingRepository>();
                var exporter = scope.ServiceProvider.GetRequiredService<ITimePostingExporter>();

                var batch = await repo.GetPendingAsync(take: 50, stoppingToken);

                foreach (var posting in batch)
                {
                    try
                    {
                        await exporter.ExportAsync(posting, stoppingToken);
                        posting.MarkPosted();
                    }
                    catch (Exception ex)
                    {
                        posting.MarkFailed(ex.Message);
                        _logger.LogError(ex, "Export failed for TimePosting {Id}", posting.Id);
                    }
                }

                if (batch.Count > 0)
                    await repo.SaveAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Export worker loop error");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}