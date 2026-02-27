using TimeKiosk.Domain.Entities;

namespace TimeKiosk.Application.Interfaces;

public interface ITimePostingExporter
{
    Task ExportAsync(TimePosting posting, CancellationToken ct);
}