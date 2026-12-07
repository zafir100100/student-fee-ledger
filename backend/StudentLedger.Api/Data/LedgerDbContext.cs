using Microsoft.EntityFrameworkCore;
using StudentLedger.Api.Domain;

namespace StudentLedger.Api.Data;

public sealed class LedgerDbContext(DbContextOptions<LedgerDbContext> options) : DbContext(options)
{
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<ProgramOffering> Programs => Set<ProgramOffering>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<EnrollmentCourse> EnrollmentCourses => Set<EnrollmentCourse>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentReversal> PaymentReversals => Set<PaymentReversal>();
    public DbSet<Counter> Counters => Set<Counter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Branch>(entity =>
        {
            entity.ToTable("Branches");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.BranchCode).HasMaxLength(3).IsFixedLength().IsRequired();
            entity.HasIndex(x => x.BranchCode).IsUnique();
            entity.Property(x => x.NextReceiptSequence).IsRequired();
        });

        modelBuilder.Entity<ProgramOffering>(entity =>
        {
            entity.ToTable("Programs");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.HasIndex(x => x.Name);
            entity.HasMany(x => x.Courses)
                .WithOne(x => x.Program)
                .HasForeignKey(x => x.ProgramOfferingId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Course>(entity =>
        {
            entity.ToTable("Courses");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(180).IsRequired();
            entity.Property(x => x.FeeAmount).IsRequired();
            entity.HasIndex(x => x.ProgramOfferingId);
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.ToTable("Students");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FullName).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(40).IsRequired();
            entity.Property(x => x.DiscountPercent).HasPrecision(5, 2);
            entity.Property(x => x.TotalFee).IsRequired();
            entity.Property(x => x.TotalDiscount).IsRequired();
            entity.Property(x => x.TotalPayable).IsRequired();
            entity.HasOne(x => x.AdmissionBranch)
                .WithMany()
                .HasForeignKey(x => x.AdmissionBranchId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Program)
                .WithMany()
                .HasForeignKey(x => x.ProgramOfferingId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Courses)
                .WithOne(x => x.Student)
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.FullName);
            entity.HasIndex(x => x.Phone);
        });

        modelBuilder.Entity<EnrollmentCourse>(entity =>
        {
            entity.ToTable("EnrollmentCourses");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.CourseNameSnapshot).HasMaxLength(180).IsRequired();
            entity.HasIndex(x => x.StudentId);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payments");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ReceiptNumber).HasMaxLength(10).IsFixedLength().IsRequired();
            entity.Property(x => x.Amount).IsRequired();
            entity.HasIndex(x => x.ReceiptNumber).IsUnique();
            entity.HasIndex(x => new { x.StudentId, x.ReceivedAtUtc });
            entity.HasIndex(x => new { x.BranchId, x.ReceivedAtUtc });
            entity.HasOne(x => x.Student)
                .WithMany(x => x.Payments)
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Branch)
                .WithMany()
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PaymentReversal>(entity =>
        {
            entity.ToTable("PaymentReversals");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => x.PaymentId).IsUnique();
            entity.HasIndex(x => x.ReversedAtUtc);
            entity.HasOne(x => x.Payment)
                .WithOne(x => x.Reversal)
                .HasForeignKey<PaymentReversal>(x => x.PaymentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Counter>(entity =>
        {
            entity.ToTable("Counters");
            entity.HasKey(x => x.Key);
            entity.Property(x => x.Key).HasMaxLength(80);
        });
    }
}
