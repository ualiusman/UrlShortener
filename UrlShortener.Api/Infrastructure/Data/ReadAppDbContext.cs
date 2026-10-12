using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Core.Models;

namespace UrlShortener.Api.Infrastructure.Data;

/// <summary>
/// Read-only DbContext pointing at the ReadConnection string.
/// Uses NoTracking by default to reduce overhead on read-only queries.
/// When a read replica is configured, point ReadConnection at it.
/// </summary>
public class ReadAppDbContext : DbContext
{
    public ReadAppDbContext(DbContextOptions<ReadAppDbContext> options) : base(options)
    {
        // Default all queries to no-tracking — this context never writes.
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
    }

    public DbSet<Url> Urls => Set<Url>();
    public DbSet<UrlClick> UrlClicks => Set<UrlClick>();
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Url>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.ShortCode)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.OriginalUrl)
                .IsRequired();

            entity.Property(x => x.CreatedAt)
                .IsRequired();

            entity.Property(x => x.ExpiresAt)
                .IsRequired(false);

            entity.HasIndex(x => x.ShortCode)
                .IsUnique()
                .HasDatabaseName("IX_Urls_ShortCode");
        });

        modelBuilder.Entity<UrlClick>(entity =>
        {
            entity.ToTable("UrlClicks");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.ShortCode)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.ClickedAt)
                .IsRequired();

            entity.Property(x => x.IpAddress)
                .HasMaxLength(45);

            entity.Property(x => x.UserAgent)
                .HasMaxLength(500);

            entity.Property(x => x.Referer)
                .HasMaxLength(500);

            entity.HasOne(x => x.Url)
                .WithMany(x => x.Clicks)
                .HasForeignKey(x => x.UrlId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => x.UrlId);

            entity.HasIndex(x => x.ClickedAt);
        });

        modelBuilder.Entity<ProcessedEvent>(entity =>
        {
            entity.HasKey(x => x.EventId);

            entity.Property(x => x.ProcessedAtUtc)
                .IsRequired();
        });
    }
}
