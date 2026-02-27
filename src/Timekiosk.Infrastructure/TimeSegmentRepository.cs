using Microsoft.EntityFrameworkCore;
using TimeKiosk.Application.Interfaces;
using TimeKiosk.Domain.Entities;
using TimeKiosk.Domain.Enums;
using TimeKiosk.Infrastructure.Persistence;

namespace TimeKiosk.Infrastructure.Repositories;

public sealed class TimeSegmentRepository : ITimeSegmentRepository
{
    private readonly TimeKioskDbContext _db;

    public TimeSegmentRepository(TimeKioskDbContext db)
    {
        _db = db;
    }

    public Task<TimeSegment?> GetActiveWorkSegmentAsync(string employeeNo, CancellationToken ct)
        => _db.TimeSegments
            .Where(s => s.EmployeeNo == employeeNo
                     && s.Type == TimeSegmentType.Work
                     && s.Status == TimeSegmentStatus.Running)
            .FirstOrDefaultAsync(ct);

    public Task<TimeSegment?> GetActiveSegmentAsync(string employeeNo, CancellationToken ct)
        => _db.TimeSegments
            .Where(s => s.EmployeeNo == employeeNo
                     && s.Status == TimeSegmentStatus.Running)
            .FirstOrDefaultAsync(ct);

    public async Task AddAsync(TimeSegment segment, CancellationToken ct)
    {
        _db.TimeSegments.Add(segment);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(TimeSegment segment, CancellationToken ct)
    {
        _db.TimeSegments.Update(segment);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<TimeSegment>> GetSegmentsAsync(string employeeNo, DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        return await _db.TimeSegments
            .Where(s => s.EmployeeNo == employeeNo)
            .Where(s => s.StartUtc >= fromUtc && s.StartUtc <= toUtc)
            .OrderBy(s => s.StartUtc)
            .ToListAsync(ct);
    }
}