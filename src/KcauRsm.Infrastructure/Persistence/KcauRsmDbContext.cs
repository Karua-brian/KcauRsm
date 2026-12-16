
using KcauRsm.Domain.Categories;
using KcauRsm.Domain.Requests;
using KcauRsm.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KcauRsm.Infrastructure.Persistence;

public sealed class KcauRsmDbContext(
    DbContextOptions<KcauRsmDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<ServiceRequest> ServiceRequests =>
        Set<ServiceRequest>();

    public DbSet<ServiceCategory> ServiceCategories =>
        Set<ServiceCategory>();

    public DbSet<RequestStatusHistory> RequestStatusHistory =>
        Set<RequestStatusHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ServiceCategory>(entity =>
        {
            entity.ToTable("Service_Categories");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(x => x.Name)
                .IsUnique();

            entity.Property(x => x.IsActive)
                .IsRequired();

            entity.HasData(
                new
                {
                    Id = Guid.Parse("10000000-0000-0000-0000-000000000001"),
                    Name = "IT Support",
                    IsActive = true
                },
                new
                {
                    Id = Guid.Parse("10000000-0000-0000-0000-000000000002"),
                    Name = "Finance",
                    IsActive = true
                },
                new
                {
                    Id = Guid.Parse("10000000-0000-0000-0000-000000000003"),
                    Name = "University Email",
                    IsActive = true
                },
                new
                {
                    Id = Guid.Parse("10000000-0000-0000-0000-000000000004"),
                    Name = "Missing Marks",
                    IsActive = true
                },
                new
                {
                    Id = Guid.Parse("10000000-0000-0000-0000-000000000005"),
                    Name = "Other Student Services",
                    IsActive = true
                }
            );
        });

        modelBuilder.Entity<ServiceRequest>(entity =>
        {
            entity.ToTable("Service_Requests");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Reference)
                .HasMaxLength(40)
                .IsRequired();

            entity.HasIndex(x => x.Reference)
                .IsUnique();

            entity.HasIndex(x => x.StudentId);

            entity.Property(x => x.Description)
                .HasMaxLength(5000)
                .IsRequired();

            entity.Property(x => x.Status)
                .HasConversion<int>()
                .IsRequired();

            entity.HasIndex(x => x.Status);

            entity.Property(x => x.ResolutionDetails)
                .HasMaxLength(5000);

            entity.Property(x => x.CreatedAt)
                .IsRequired();

            entity.Property(x => x.UpdatedAt)
                .IsRequired();

            entity.HasOne<ServiceCategory>()
                .WithMany()
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(x => x.StatusHistory)
                .WithOne()
                .HasForeignKey(x => x.ServiceRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Navigation(x => x.StatusHistory)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<RequestStatusHistory>(entity =>
        {
            entity.ToTable("Request_Status_History");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.PreviousStatus)
                .HasConversion<int?>();

            entity.Property(x => x.NewStatus)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(x => x.ActorId)
                .IsRequired();

            entity.Property(x => x.OccurredAt)
                .IsRequired();

            entity.Property(x => x.Note)
                .HasMaxLength(1000);
        });
    }
}
