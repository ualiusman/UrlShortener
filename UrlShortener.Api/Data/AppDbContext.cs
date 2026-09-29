using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Models;

namespace UrlShortener.Api.Data
{
    public class AppDbContext: DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) 
        {
        }

        public DbSet<Url> Urls => Set<Url>();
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
        }
    }



}
