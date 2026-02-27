using TimeKiosk.Domain.Entities;

namespace TimeKiosk.Application.Interfaces;

public interface ITimePostingRepository
{
    Task AddAsync(TimePosting posting, CancellationToken ct);
    Task<List<TimePosting>> GetPendingAsync(int take, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
}
