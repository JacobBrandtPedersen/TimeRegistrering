using TimeKiosk.Application.Interfaces;
using TimeKiosk.Domain.Entities;
using TimeKiosk.Domain.Enums;

namespace TimeKiosk.Application.Tests.Fakes;

public sealed class InMemoryTimeSegmentRepository : ITimeSegmentRepository
{
    private readonly List<TimeSegment> _segments = new();

    public Task<TimeSegment?> GetActiveWorkSegmentAsync(string employeeNo, CancellationToken ct)
    {
        var active = _segments.FirstOrDefault(s =>
            s.EmployeeNo == employeeNo &&
            s.Type == TimeSegmentType.Work &&
            s.Status == TimeSegmentStatus.Running);

        return Task.FromResult(active);
    }

    public Task AddAsync(TimeSegment segment, CancellationToken ct)
    {
        _segments.Add(segment);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(TimeSegment segment, CancellationToken ct)
    {
        // In-memory: objektet er allerede opdateret (reference).
        return Task.CompletedTask;
    }

    public IReadOnlyList<TimeSegment> All => _segments;

    public Task<TimeSegment?> GetActiveSegmentAsync(string employeeNo, CancellationToken ct)
    {
        var active = _segments.FirstOrDefault(s =>
            s.EmployeeNo == employeeNo &&
            s.Status == TimeSegmentStatus.Running);

        return Task.FromResult(active);
    }

    public Task<IReadOnlyList<TimeSegment>> GetSegmentsAsync(
    string employeeNo,
    DateTime fromUtc,
    DateTime toUtc,
    CancellationToken ct)
    {
        var list = _segments
            .Where(s => s.EmployeeNo == employeeNo)
            .Where(s => s.StartUtc >= fromUtc && s.StartUtc <= toUtc)
            .ToList()
            .AsReadOnly();

        return Task.FromResult((IReadOnlyList<TimeSegment>)list);
    }

}