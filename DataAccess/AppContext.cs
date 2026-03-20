using DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace DataAccess
{
    internal class AppContext(DbContextOptions<AppContext> options) : DbContext(options)
    {
        public DbSet<User> Users { get; set; }
        public DbSet<ToDo> ToDos { get; set; }
        public DbSet<TimePlan> TimePlans { get; set; }
        public DbSet<TimeSlot> TimeSlots { get; set; }
        public DbSet<ScheduledTask> ScheduledTasks { get; set; }
        public DbSet<UserCalendar> UserCalendars { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>().HasKey(x => x.Id);

            modelBuilder.Entity<ToDo>(entity =>
            {
                entity.HasKey(x => x.Id);
                entity.ToTable(t => t.HasCheckConstraint("CK_ToDos_Priority", "\"Priority\" IN (0, 1, 2)"));

                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .IsRequired();

                entity.HasOne<TimePlan>()
                    .WithMany()
                    .HasForeignKey(x => x.TimePlanId)
                    .IsRequired();

                entity.Property(x => x.Deadline)
                    .IsRequired(false);

                entity.Property(x => x.Notes)
                    .IsRequired(false);
            });

            modelBuilder.Entity<TimePlan>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .IsRequired();

                entity.Property(x => x.Name)
                    .IsRequired()
                    .IsUnicode();

                entity.Property(x => x.IsDefault)
                    .HasDefaultValue(false);
            });

            modelBuilder.Entity<TimeSlot>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasOne<TimePlan>()
                    .WithMany(x => x.Slots)
                    .HasForeignKey(x => x.TimePlanId)
                    .IsRequired();
            });

            modelBuilder.Entity<ScheduledTask>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasOne<ToDo>()
                    .WithMany()
                    .HasForeignKey(x => x.TaskId)
                    .IsRequired();
            });

            modelBuilder.Entity<UserCalendar>(entity =>
            {
                entity.HasKey(x => x.UserCalendarId);
                entity.ToTable("userCalendars");

                entity.Property(x => x.Title)
                    .IsRequired();

                entity.Property(x => x.Format)
                    .IsRequired();

                entity.Property(x => x.Link)
                    .IsRequired();

                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .IsRequired();
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}
