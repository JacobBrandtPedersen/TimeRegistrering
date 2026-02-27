using TimeKiosk.Application.Interfaces;
using TimeKiosk.Domain.Entities;
using TimeKiosk.Domain.Enums;
using TimeKiosk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace TimeKiosk.Infrastructure.Repositories;

public sealed class TimePostingRepository : ITimePostingRepository
{
    private readonly TimeKioskDbContext _db;

    public TimePostingRepository(TimeKioskDbContext db) => _db = db;

    public async Task AddAsync(TimePosting posting, CancellationToken ct)
    {
        _db.TimePostings.Add(posting);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<TimePosting>> GetPendingAsync(int take, CancellationToken ct)
    {
        return await _db.TimePostings
            .Where(x => x.Status == PostingStatus.Pending
                     || x.Status == PostingStatus.Failed)
            .OrderBy(x => x.Id)
            .Take(take)
            .ToListAsync(ct);
    }

    public Task SaveAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}