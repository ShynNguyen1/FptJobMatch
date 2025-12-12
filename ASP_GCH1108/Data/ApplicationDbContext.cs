using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ASP_GCH1108.Models;

namespace ASP_GCH1108.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public DbSet<ASP_GCH1108.Models.JobList> JobList { get; set; } = default!;
        public DbSet<ASP_GCH1108.Models.JobApplication> JobApplication { get; set; } = default!;
        public DbSet<ASP_GCH1108.Models.Profile> Profile { get; set; } = default!;

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            base.OnConfiguring(optionsBuilder);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Configure foreign key relationships
            modelBuilder.Entity<Models.JobList>()
                .HasOne(j => j.User)
                .WithMany()
                .HasForeignKey(j => j.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Models.JobApplication>()
                .HasOne(j => j.User)
                .WithMany()
                .HasForeignKey(j => j.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Models.JobApplication>()
                .HasOne(j => j.JobList)
                .WithMany(j => j.Application)
                .HasForeignKey(j => j.JobId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Models.Profile>()
                .HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
