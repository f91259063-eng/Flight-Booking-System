using Flight_Booking_System.Models;
using Flight_Booking_System.Models.Identity;
using Flight_Booking_System.Models.Rewards;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Flight_Booking_System.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<NotificationRead> NotificationReads { get; set; }
        public DbSet<ActivityLog> ActivityLogs { get; set; }
        public DbSet<Setting> settings { get; set; }
        public DbSet<city> Cities { get; set; }
        public DbSet<Airline> Airlines { get; set; }
        public DbSet<Aircraft> Aircrafts { get; set; }
        public DbSet<AircraftClass> AircraftClasses { get; set; }
        public DbSet<Class> Classes { get; set; }
        public DbSet<Seat> Seats { get; set; }
        public DbSet<AirPort> AirPorts { get; set; }
        public DbSet<RewardAccount> RewardAccounts { get; set; }

        public DbSet<RewardTransaction> RewardTransactions { get; set; }
        public DbSet<Flight_Booking_System.Models.Route> Routes { get; set; }

        public DbSet<Flight> Flights { get; set; }
        public DbSet<Passenger> Passengers { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<UserSession> UserSessions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // =========================
            // Route → From Airport
            // =========================

            modelBuilder.Entity<Flight_Booking_System.Models.Route>()
                .HasOne(r => r.FromAirport)
                .WithMany(a => a.FromRoutes)
                .HasForeignKey(r => r.FromAirportId)
                .OnDelete(DeleteBehavior.Restrict);

            // =========================
            // Route → To Airport
            // =========================

            modelBuilder.Entity<Flight_Booking_System.Models.Route>()
                .HasOne(r => r.ToAirport)
                .WithMany(a => a.ToRoutes)
                .HasForeignKey(r => r.ToAirportId)
                .OnDelete(DeleteBehavior.Restrict);


            // =========================
            // Aircraft → Airline
            // =========================

            modelBuilder.Entity<Aircraft>()
                .HasOne(a => a.Airline)
                .WithMany()
                .HasForeignKey(a => a.AirlineId)
                .OnDelete(DeleteBehavior.Restrict);


            // =========================
            // Flight → Airline
            // =========================

            modelBuilder.Entity<Flight>()
                .HasOne(f => f.Airline)
                .WithMany()
                .HasForeignKey(f => f.AirlineId)
                .OnDelete(DeleteBehavior.Restrict);


            // =========================
            // Flight → Aircraft
            // =========================

            modelBuilder.Entity<Flight>()
                .HasOne(f => f.Aircraft)
                .WithMany()
                .HasForeignKey(f => f.AircraftId)
                .OnDelete(DeleteBehavior.Restrict);


            // =========================
            // Flight → Route
            // =========================

            modelBuilder.Entity<Flight>()
                .HasOne(f => f.Route)
                .WithMany()
                .HasForeignKey(f => f.RouteId)
                .OnDelete(DeleteBehavior.Restrict);

            // =========================
            // Reward Account → User
            // =========================

            modelBuilder.Entity<RewardAccount>()
        .HasIndex(x => x.UserId)
        .IsUnique();

            modelBuilder.Entity<RewardAccount>()
        .HasOne(x => x.User)
        .WithOne()
        .HasForeignKey<RewardAccount>(x => x.UserId)
        .OnDelete(DeleteBehavior.Restrict);


            // =========================
            // Reward Transaction → User
            // =========================

            modelBuilder.Entity<RewardTransaction>()
        .HasOne(x => x.User)
        .WithMany()
        .HasForeignKey(x => x.UserId)
        .OnDelete(DeleteBehavior.Restrict);


            // =========================
            // Reward Transaction → Booking
            // =========================

            modelBuilder.Entity<RewardTransaction>()
        .HasOne(x => x.Booking)
        .WithMany()
        .HasForeignKey(x => x.BookingId)
        .OnDelete(DeleteBehavior.Restrict);


            // =========================
            // Reward Transaction → Reference Key
            // =========================

            modelBuilder.Entity<RewardTransaction>()
        .HasIndex(x => x.ReferenceKey)
        .IsUnique();


            // =========================
            // Reward Account → Points
            // =========================

            modelBuilder.Entity<RewardAccount>()
        .ToTable(t => t.HasCheckConstraint(
            "CK_RewardAccount_AvailablePoints",
            "[AvailablePoints] >= 0"));

            modelBuilder.Entity<RewardAccount>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_RewardAccount_TotalPoints",
                    "[TotalEarnedPoints] >= 0 AND [TotalRedeemedPoints] >= 0"));

            modelBuilder.Entity<RewardTransaction>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_RewardTransaction_Points",
                    "[Points] > 0"));

            // =========================
            // Notification → Reads
            // =========================

            modelBuilder.Entity<Notification>()
                .HasMany(n => n.Reads)
                .WithOne(r => r.Notification)
                .HasForeignKey(r => r.NotificationId)
                .OnDelete(DeleteBehavior.Cascade);

            // =========================
            // NotificationRead → User
            // =========================

            modelBuilder.Entity<NotificationRead>()
                .HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // =========================
            // Prevent duplicate reads
            // =========================

            modelBuilder.Entity<NotificationRead>()
                .HasIndex(r => new { r.NotificationId, r.UserId })
                .IsUnique();

            // =========================
            // UserSession → User
            // =========================

            modelBuilder.Entity<UserSession>()
                .HasOne(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // =========================
            // UserSession → ActivityLogs
            // =========================

            modelBuilder.Entity<ActivityLog>()
                .HasOne(a => a.Session)
                .WithMany(s => s.ActivityLogs)
                .HasForeignKey(a => a.SessionId)
                .OnDelete(DeleteBehavior.SetNull);

            // =========================
            // UserSession → User Index
            // =========================

            modelBuilder.Entity<UserSession>()
                .HasIndex(s => s.UserId);

        }
   
    
    
    }
}