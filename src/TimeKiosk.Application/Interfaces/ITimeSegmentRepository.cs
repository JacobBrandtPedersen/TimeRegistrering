using TimeKiosk.Domain.Entities;

namespace TimeKiosk.Application.Interfaces;

public interface ITimeSegmentRepository
{
    Task<TimeSegment?> GetActiveWorkSegmentAsync(string employeeNo, CancellationToken ct);
    Task AddAsync(TimeSegment segment, CancellationToken ct);
    Task UpdateAsync(TimeSegment segment, CancellationToken ct);
    Task<TimeSegment?> GetActiveSegmentAsync(string employeeNo, CancellationToken ct);
    Task<IReadOnlyList<TimeSegment>> GetSegmentsAsync(
    string employeeNo,
    DateTime fromUtc,
    DateTime toUtc,
    CancellationToken ct);
}