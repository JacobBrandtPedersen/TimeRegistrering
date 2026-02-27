using TimeKiosk.Domain.Entities;
using TimeKiosk.Domain.Enums;
using TimeKiosk.Domain.Exceptions;

namespace TimeKiosk.Domain.Tests;

public class TimeSegmentTests
{
    [Fact]
    public void Close_SetsEndAndStatus()
    {
        var start = DateTime.SpecifyKind(DateTime.UtcNow.AddMinutes(-10), DateTimeKind.Utc);
        var end = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);

        var seg = new TimeSegment("E001", "PO123", "10", TimeSegmentType.Work, start);
        seg.Close(end);

        Assert.Equal(TimeSegmentStatus.Closed, seg.Status);
        Assert.Equal(end, seg.EndUtc);
        Assert.True(seg.GetDuration().TotalMinutes >= 9);
    }

    [Fact]
    public void Close_Throws_WhenEndBeforeStart()
    {
        var start = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);
        var end = DateTime.SpecifyKind(DateTime.UtcNow.AddMinutes(-1), DateTimeKind.Utc);

        var seg = new TimeSegment("E001", "PO123", "10", TimeSegmentType.Work, start);

        Assert.Throws<DomainRuleException>(() => seg.Close(end));
    }
}