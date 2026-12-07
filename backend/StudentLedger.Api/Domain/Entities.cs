namespace StudentLedger.Api.Domain;

public sealed class Branch
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string BranchCode { get; set; } = string.Empty;
    public long NextReceiptSequence { get; set; } = 1;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ProgramOffering
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public List<Course> Courses { get; set; } = [];
}

public sealed class Course
{
    public int Id { get; set; }
    public int ProgramOfferingId { get; set; }
    public ProgramOffering Program { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public long FeeAmount { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class Student
{
    public int Id { get; set; }
    public int AdmissionBranchId { get; set; }
    public Branch AdmissionBranch { get; set; } = null!;
    public int ProgramOfferingId { get; set; }
    public ProgramOffering Program { get; set; } = null!;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public decimal DiscountPercent { get; set; }
    public long TotalFee { get; set; }
    public long TotalDiscount { get; set; }
    public long TotalPayable { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public List<EnrollmentCourse> Courses { get; set; } = [];
    public List<Payment> Payments { get; set; } = [];
}

public sealed class EnrollmentCourse
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int CourseId { get; set; }
    public string CourseNameSnapshot { get; set; } = string.Empty;
    public long FeeSnapshot { get; set; }
    public long DiscountSnapshot { get; set; }
    public long PayableSnapshot { get; set; }
}

public sealed class Payment
{
    public long Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public string ReceiptNumber { get; set; } = string.Empty;
    public long Amount { get; set; }
    public DateTime ReceivedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public PaymentReversal? Reversal { get; set; }
}

public sealed class PaymentReversal
{
    public long Id { get; set; }
    public long PaymentId { get; set; }
    public Payment Payment { get; set; } = null!;
    public long Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime ReversedAtUtc { get; set; }
}

public sealed class Counter
{
    public string Key { get; set; } = string.Empty;
    public long Value { get; set; }
}
