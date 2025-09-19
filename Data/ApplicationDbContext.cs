using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TourismManagementSystem.Models; // This allows DbContext to see your custom models

namespace TourismManagementSystem.Data // This namespace should match your new Data folder
{
    // This DbContext inherits from IdentityDbContext, which means it will automatically
    // include all the tables needed for ASP.NET Core Identity (users, roles, claims, etc.).
    // We also specify our custom ApplicationUser model.
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Add DbSet properties for all your custom models.
        // These will become tables in your database.
        public DbSet<TravelAgentProfile> TravelAgentProfiles { get; set; }
        public DbSet<Tour> Tours { get; set; }
        public DbSet<TourDate> TourDates { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Feedback> Feedbacks { get; set; }

        // This method is used to configure the database schema further, beyond what
        // conventions and data annotations provide.
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>()
                .HasOne(u => u.TravelAgentProfile)
                .WithOne(p => p.ApplicationUser)
                .HasForeignKey<TravelAgentProfile>(p => p.ApplicationUserId)
                .IsRequired(false);

            builder.Entity<Tour>()
                .HasMany(t => t.TourDates)
                .WithOne(td => td.Tour)
                .OnDelete(DeleteBehavior.Cascade);

            // ***************************************************************
            // FIX: Change this from Cascade to Restrict to break the cycle
            // ***************************************************************
            builder.Entity<Tour>()
                .HasMany(t => t.Bookings)
                .WithOne(b => b.Tour)
                .OnDelete(DeleteBehavior.Restrict); // <-- CHANGED HERE!

            builder.Entity<Tour>()
                .HasMany(t => t.Feedbacks)
                .WithOne(f => f.Tour)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<TourDate>()
                .HasMany(td => td.Bookings)
                .WithOne(b => b.TourDate)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}