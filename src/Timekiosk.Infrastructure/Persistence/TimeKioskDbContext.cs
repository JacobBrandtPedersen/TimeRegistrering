using Microsoft.EntityFrameworkCore;
using TimeKiosk.Domain.Entities;

namespace TimeKiosk.Infrastructure.Persistence;

public sealed class TimeKioskDbContext : DbContext
{
    public TimeKioskDbContext(DbContextOptions<TimeKioskDbContext> options) : base(options) { }

    public DbSet<TimeSegment> TimeSegments => Set<TimeSegment>();
    public DbSet<TimePosting> TimePostings => Set<TimePosting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TimeSegment>(b =>
        {
            b.HasKey(x => x.Id);

            b.Property(x => x.EmployeeNo).IsRequired();
            b.Property(x => x.ProdOrderNo).IsRequired();
            b.Property(x => x.OperationNo).IsRequired();

            b.Property(x => x.Type).IsRequired();
            b.Property(x => x.Status).IsRequired();

            b.Property(x => x.StartUtc).IsRequired();
            b.Property(x => x.EndUtc);
        });

        modelBuilder.Entity<TimePosting>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.EmployeeNo).IsRequired();
            b.Property(x => x.ProdOrderNo).IsRequired();
            b.Property(x => x.OperationNo).IsRequired();
            b.Property(x => x.FromUtc).IsRequired();
            b.Property(x => x.ToUtc).IsRequired();
            b.Property(x => x.Minutes).IsRequired();
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.Attempts).IsRequired();
            b.Property(x => x.CreatedUtc).IsRequired();
        });
    }
}