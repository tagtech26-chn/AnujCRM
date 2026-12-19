using Microsoft.EntityFrameworkCore;
using AnujCRM.Models;
using BCrypt.Net;

namespace AnujCRM.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Company> Companies => Set<Company>();
        public DbSet<Contact> Contacts => Set<Contact>();
        public DbSet<ContactTag> ContactTags => Set<ContactTag>();
        public DbSet<Deal> Deals => Set<Deal>();
        public DbSet<TaskItem> Tasks => Set<TaskItem>();
        public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
        public DbSet<Holidays> Holidays => Set<Holidays>();
        public DbSet<ActivityVisit> ActivityVisits => Set<ActivityVisit>();

        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);

            mb.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            mb.Entity<Contact>()
                .HasIndex(c => c.Email);

            mb.Entity<Deal>()
                .HasIndex(d => d.Stage);


            mb.Entity<Contact>()
                .HasOne(c => c.Company)
                .WithMany(co => co.Contacts)
                .HasForeignKey(c => c.CompanyId)
                .OnDelete(DeleteBehavior.SetNull);

            mb.Entity<Deal>()
                .HasOne(d => d.Contact)
                .WithMany(c => c.Deals)
                .HasForeignKey(d => d.ContactId)
                .OnDelete(DeleteBehavior.SetNull);

            mb.Entity<Deal>()
                .HasOne(d => d.Company)
                .WithMany(co => co.Deals)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.SetNull);

            mb.Entity<TaskItem>()
                .HasOne(t => t.AssignedUser)
                .WithMany(u => u.Tasks)
                .HasForeignKey(t => t.AssignedTo)
                .OnDelete(DeleteBehavior.SetNull);

            mb.Entity<TaskItem>()
                .HasOne(t => t.Contact)
                .WithMany(c => c.Tasks)
                .HasForeignKey(t => t.ContactId)
                .OnDelete(DeleteBehavior.SetNull);

            mb.Entity<TaskItem>()
                .HasOne(t => t.Deal)
                .WithMany()
                .HasForeignKey(t => t.DealId)
                .OnDelete(DeleteBehavior.SetNull);


            mb.Entity<CalendarEvent>()
                .HasOne(e => e.Deal)
                .WithMany()
                .HasForeignKey(e => e.DealId)
                .OnDelete(DeleteBehavior.SetNull);

            mb.Entity<CalendarEvent>()
                .HasOne(e => e.Contact)
                .WithMany()
                .HasForeignKey(e => e.ContactId)
                .OnDelete(DeleteBehavior.SetNull);

            mb.Entity<ActivityVisit>(entity =>
            {
                entity.Property(e => e.CheckInLatitude).HasPrecision(10, 7);
                entity.Property(e => e.CheckInLongitude).HasPrecision(10, 7);
                entity.Property(e => e.CheckOutLatitude).HasPrecision(10, 7);
                entity.Property(e => e.CheckOutLongitude).HasPrecision(10, 7);
            });
        }
    }
}
