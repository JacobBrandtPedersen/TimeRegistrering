
using TimeKiosk.Domain.Enums;

namespace TimeKiosk.Domain.Entities;

public sealed class TimePosting
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public string EmployeeNo { get; private set; } = default!;
    public string ProdOrderNo { get; private set; } = default!;
    public string OperationNo { get; private set; } = default!;

    public DateTime FromUtc { get; private set; }
    public DateTime ToUtc { get; private set; }
    public int Minutes { get; private set; }

    public PostingStatus Status { get; private set; } = PostingStatus.Pending;
    public int Attempts { get; private set; }
    public string? LastError { get; private set; }
    public DateTime CreatedUtc { get; private set; } = DateTime.UtcNow;

    private TimePosting() { } // EF

    public TimePosting(string employeeNo, string prodOrderNo, string operationNo, DateTime fromUtc, DateTime toUtc, int minutes)
    {
        EmployeeNo = employeeNo;
        ProdOrderNo = prodOrderNo;
        OperationNo = operationNo;
        FromUtc = fromUtc;
        ToUtc = toUtc;
        Minutes = minutes;
    }

    public void MarkFailed(string error)
    {
        Attempts++;
        LastError = error;
        Status = PostingStatus.Failed;
    }

    public void MarkPosted()
    {
        Status = PostingStatus.Posted;
        LastError = null;
    }
}