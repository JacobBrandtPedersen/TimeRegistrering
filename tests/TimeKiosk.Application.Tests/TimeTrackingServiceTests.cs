using TimeKiosk.Application.Tests.Fakes;
using TimeKiosk.Application.UseCases.TimeTracking;
using TimeKiosk.Domain.Enums;
using TimeKiosk.Domain.Exceptions;

namespace TimeKiosk.Application.Tests;

public class TimeTrackingServiceTests
{
    [Fact]
    public async Task StartWork_Throws_IfAlreadyActive()
    {
        var repo = new InMemoryTimeSegmentRepository();
        var svc = new TimeTrackingService(repo);

        var start = DateTime.UtcNow;

        await svc.StartWorkAsync("E001", "PO1", "10", start, CancellationToken.None);

        await Assert.ThrowsAsync<DomainRuleException>(() =>
            svc.StartWorkAsync("E001", "PO1", "20", start.AddMinutes(1), CancellationToken.None));
    }

    [Fact]
    public async Task Stop_Closes_ActiveSegment()
    {
        var repo = new InMemoryTimeSegmentRepository();
        var svc = new TimeTrackingService(repo);

        var start = DateTime.UtcNow.AddMinutes(-5);
        var stop = DateTime.UtcNow;

        var seg = await svc.StartWorkAsync("E001", "PO1", "10", start, CancellationToken.None);
        await svc.StopAsync("E001", stop, CancellationToken.None);

        Assert.NotNull(seg.EndUtc);
        Assert.True(seg.EndUtc.Value <= stop.AddSeconds(1));
    }

    [Fact]
    public async Task Switch_ClosesActiveAndStartsNew()
    {
        var repo = new InMemoryTimeSegmentRepository();
        var svc = new TimeTrackingService(repo);

        var t0 = DateTime.UtcNow.AddMinutes(-10);
        var t1 = DateTime.UtcNow;

        var first = await svc.StartWorkAsync("E001", "PO1", "10", t0, CancellationToken.None);

        var second = await svc.SwitchAsync("E001", "PO2", "20", t1, CancellationToken.None);

        Assert.NotNull(first.EndUtc);
        Assert.Equal("PO2", second.ProdOrderNo);
        Assert.Equal("20", second.OperationNo);
        Assert.Null(second.EndUtc);
    }

    [Fact]
    public async Task Pause_Then_Resume_CreatesBreakAndNewWork()
    {
        var repo = new InMemoryTimeSegmentRepository();
        var svc = new TimeTrackingService(repo);

        var t0 = DateTime.UtcNow.AddMinutes(-20);
        var t1 = DateTime.UtcNow.AddMinutes(-10);
        var t2 = DateTime.UtcNow;

        await svc.StartWorkAsync("E001", "PO1", "10", t0, CancellationToken.None);
        await svc.PauseAsync("E001", t1, CancellationToken.None);
        await svc.ResumeAsync("E001", t2, CancellationToken.None);

        Assert.Equal(3, repo.All.Count); // Work + Break + Work
    }

    public class TimeTrackingTotalsTests
    {
        [Fact]
        public async Task GetWorkTotals_Returns_25_Minutes_Work_Excluding_Break()
        {
            // Arrange
            var repo = new InMemoryTimeSegmentRepository();
            var svc = new TimeTrackingService(repo);

            // Faste tider (UTC) så testen er stabil
            var t0 = new DateTime(2026, 02, 25, 08, 00, 00, DateTimeKind.Utc); // start work
            var t1 = t0.AddMinutes(10);                                        // pause efter 10 min
            var t2 = t1.AddMinutes(5);                                         // resume efter 5 min pause
            var t3 = t2.AddMinutes(15);                                        // stop efter 15 min work

            // Act - scenarie
            await svc.StartWorkAsync("E001", "PO1", "10", t0, CancellationToken.None);
            await svc.PauseAsync("E001", t1, CancellationToken.None);
            await svc.ResumeAsync("E001", t2, CancellationToken.None);
            await svc.StopAsync("E001", t3, CancellationToken.None);

            // Act - totals
            var totals = await svc.GetWorkTotalsAsync(
                "E001",
                fromUtc: t0.AddHours(-1),
                toUtc: t3.AddHours(1),
                CancellationToken.None);

            // Assert
            Assert.True(totals.TryGetValue(("PO1", "10"), out var time));
            Assert.Equal(TimeSpan.FromMinutes(25), time);

            // Bonus: sanity check - break tæller ikke
            Assert.DoesNotContain(repo.All, s => s.Type == TimeSegmentType.Break && s.GetDuration() == time);
        }
    }

}