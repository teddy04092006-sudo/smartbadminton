using Microsoft.EntityFrameworkCore;
using SmartBadminton.Domain.Entities;

namespace SmartBadminton.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Court> Courts => Set<Court>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<MatchParticipant> MatchParticipants => Set<MatchParticipant>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.FullName).IsRequired().HasMaxLength(150);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(150);
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.PhoneNumber).HasMaxLength(20);
            entity.Property(u => u.EloRating).HasDefaultValue(1000);
            entity.Property(u => u.SkillLevel).HasConversion<string>().HasMaxLength(30);
            entity.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<Court>(entity =>
        {
            entity.ToTable("Courts");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).IsRequired().HasMaxLength(150);
            entity.Property(c => c.BasePricePerHour).HasColumnType("decimal(18,2)");
            entity.Property(c => c.PeakHourPrice).HasColumnType("decimal(18,2)");
            entity.Property(c => c.Status).HasConversion<string>().HasMaxLength(30);
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.ToTable("Bookings");
            entity.HasKey(b => b.Id);
            entity.Property(b => b.BookingDate).HasColumnType("date");
            entity.Property(b => b.StartTime).HasColumnType("time");
            entity.Property(b => b.EndTime).HasColumnType("time");
            entity.Property(b => b.TotalCourtPrice).HasColumnType("decimal(18,2)");
            entity.Property(b => b.Status).HasConversion<string>().HasMaxLength(30);
            entity.Property(b => b.IsOpenForMatchmaking).HasDefaultValue(false);
            entity.Property(b => b.NeededPlayersCount).HasDefaultValue(0);

            entity.HasIndex(b => new { b.CourtId, b.BookingDate, b.StartTime, b.EndTime });

            entity.HasOne(b => b.Court)
                .WithMany(c => c.Bookings)
                .HasForeignKey(b => b.CourtId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(b => b.User)
                .WithMany(u => u.Bookings)
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MatchParticipant>(entity =>
        {
            entity.ToTable("MatchParticipants");
            entity.HasKey(mp => mp.Id);
            entity.Property(mp => mp.Team).HasConversion<string>().HasMaxLength(10);
            entity.Property(mp => mp.AmountToPay).HasColumnType("decimal(18,2)");
            entity.Property(mp => mp.IsPaid).HasDefaultValue(false);

            entity.HasIndex(mp => new { mp.BookingId, mp.UserId }).IsUnique();

            entity.HasOne(mp => mp.Booking)
                .WithMany(b => b.MatchParticipants)
                .HasForeignKey(mp => mp.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(mp => mp.User)
                .WithMany(u => u.MatchParticipants)
                .HasForeignKey(mp => mp.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
