using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TimeKiosk.Domain.Enums;
using TimeKiosk.Domain.Exceptions;

namespace TimeKiosk.Domain.Entities;

public sealed class TimeSegment
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public string EmployeeNo { get; private set; } = default!;
    public string ProdOrderNo { get; private set; } = default!;
    public string OperationNo { get; private set; } = default!;

    public TimeSegmentType Type { get; private set; }
    public TimeSegmentStatus Status { get; private set; } = TimeSegmentStatus.Running;

    public DateTime StartUtc { get; private set; }
    public DateTime? EndUtc { get; private set; }

    private TimeSegment() { } // til ORM senerev

    public TimeSegment(
        string employeeNo,
        string prodOrderNo,
        string operationNo,
        TimeSegmentType type,
        DateTime startUtc)
    {
        EmployeeNo = Require(employeeNo, nameof(employeeNo));
        ProdOrderNo = Require(prodOrderNo, nameof(prodOrderNo));
        OperationNo = Require(operationNo, nameof(operationNo));
        Type = type;

        if (startUtc.Kind != DateTimeKind.Utc)
            throw new DomainRuleException("StartUtc skal være UTC.");

        StartUtc = startUtc;
    }

    public void Close(DateTime endUtc)
    {
        if (Status == TimeSegmentStatus.Closed)
            throw new DomainRuleException("Segmentet er allerede lukket.");

        if (endUtc.Kind != DateTimeKind.Utc)
            throw new DomainRuleException("EndUtc skal være UTC.");

        if (endUtc < StartUtc)
            throw new DomainRuleException("EndUtc må ikke være før StartUtc.");

        EndUtc = endUtc;
        Status = TimeSegmentStatus.Closed;
    }

    public TimeSpan GetDuration()
    {
        if (Status != TimeSegmentStatus.Closed || EndUtc is null)
            throw new DomainRuleException("Kan kun beregne varighed på et lukket segment.");

        return EndUtc.Value - StartUtc;
    }

    private static string Require(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainRuleException($"{name} må ikke være tom.");
        return value.Trim();
    }
}