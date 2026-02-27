using TimeKiosk.Application.Interfaces;
using TimeKiosk.Domain.Entities;
using TimeKiosk.Domain.Enums;
using TimeKiosk.Domain.Exceptions;

namespace TimeKiosk.Application.UseCases.TimeTracking;

public sealed class TimeTrackingService
{
    private readonly ITimeSegmentRepository _repo;
    private readonly ITimePostingRepository _postings;
    public TimeTrackingService(ITimeSegmentRepository repo, ITimePostingRepository postings)
    {
        _repo = repo;
        _postings = postings;
    }


    public async Task<TimeSegment> StartWorkAsync(
        string employeeNo,
        string prodOrderNo,
        string operationNo,
        DateTime startUtc,
        CancellationToken ct)
    {
        var active = await _repo.GetActiveWorkSegmentAsync(employeeNo, ct);
        if (active is not null)
            throw new DomainRuleException("Medarbejderen har allerede en aktiv opgave. Stop eller skift først.");

        var seg = new TimeSegment(employeeNo, prodOrderNo, operationNo, TimeSegmentType.Work, startUtc);
        await _repo.AddAsync(seg, ct);
        return seg;
    }

    public async Task PauseAsync(string employeeNo, DateTime pauseUtc, CancellationToken ct)
    {
        var active = await _repo.GetActiveWorkSegmentAsync(employeeNo, ct);
        if (active is null)
            throw new DomainRuleException("Kan ikke pause. Ingen aktiv opgave.");

        active.Close(pauseUtc);
        await _repo.UpdateAsync(active, ct);

        var breakSeg = new TimeSegment(
            employeeNo,
            active.ProdOrderNo,
            active.OperationNo,
            TimeSegmentType.Break,
            pauseUtc);

        await _repo.AddAsync(breakSeg, ct);
    }

    public async Task StopAsync(string employeeNo, DateTime stopUtc, CancellationToken ct)
    {
        var active = await _repo.GetActiveWorkSegmentAsync(employeeNo, ct);
        if (active is null)
            throw new DomainRuleException("Kan ikke stoppe. Ingen aktiv opgave.");

        active.Close(stopUtc);
        var minutes = (int)Math.Round((active.EndUtc!.Value - active.StartUtc).TotalMinutes);
        await _postings.AddAsync(new TimePosting(active.EmployeeNo, active.ProdOrderNo, active.OperationNo, active.StartUtc, active.EndUtc.Value, minutes), ct);
        await _repo.UpdateAsync(active, ct);
    }

    public async Task<TimeSegment> SwitchAsync(
    string employeeNo,
    string newProdOrderNo,
    string newOperationNo,
    DateTime switchUtc,
    CancellationToken ct)
    {
        // Luk aktiv work hvis den findes
        var active = await _repo.GetActiveWorkSegmentAsync(employeeNo, ct);
        if (active is not null)
        {
            active.Close(switchUtc);
            await _repo.UpdateAsync(active, ct);
        }

        // Start nyt work-segment
        var newSeg = new TimeSegment(employeeNo, newProdOrderNo, newOperationNo, TimeSegmentType.Work, switchUtc);
        await _repo.AddAsync(newSeg, ct);
        return newSeg;
    }
    public async Task ResumeAsync(string employeeNo, DateTime resumeUtc, CancellationToken ct)
    {
        var active = await _repo.GetActiveSegmentAsync(employeeNo, ct);
        if (active is null || active.Type != TimeSegmentType.Break)
            throw new DomainRuleException("Kan ikke resume. Ingen aktiv pause.");

        active.Close(resumeUtc);
        await _repo.UpdateAsync(active, ct);

        var workSeg = new TimeSegment(
            employeeNo,
            active.ProdOrderNo,
            active.OperationNo,
            TimeSegmentType.Work,
            resumeUtc);

        await _repo.AddAsync(workSeg, ct);
    }

    public async Task<Dictionary<(string ProdOrderNo, string OperationNo), TimeSpan>> GetWorkTotalsAsync(
    string employeeNo,
    DateTime fromUtc,
    DateTime toUtc,
    CancellationToken ct)
    {
        var segments = await _repo.GetSegmentsAsync(employeeNo, fromUtc, toUtc, ct);

        return segments
            .Where(s => s.Type == TimeSegmentType.Work)
            .Where(s => s.Status == TimeSegmentStatus.Closed)
            .GroupBy(s => (s.ProdOrderNo, s.OperationNo))
            .ToDictionary(
                g => g.Key,
                g => TimeSpan.FromSeconds(g.Sum(x => x.GetDuration().TotalSeconds))
            );
    }


}