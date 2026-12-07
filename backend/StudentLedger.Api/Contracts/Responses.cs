namespace StudentLedger.Api.Contracts;

public sealed record BranchResponse(
    int Id,
    string Name,
    string BranchCode);

public sealed record CourseResponse(
    int Id,
    string Name,
    long FeeAmount);

public sealed record ProgramResponse(
    int Id,
    string Name,
    string? Description,
    IReadOnlyList<CourseResponse> Courses);

public sealed record StudentListResponse(
    int Id,
    string FullName,
    string Phone,
    int AdmissionBranchId,
    string AdmissionBranchName,
    int ProgramId,
    string ProgramName,
    long TotalPayable,
    long TotalPaid,
    long Due,
    DateTime CreatedAtUtc);

public sealed record EnrollmentCourseResponse(
    int CourseId,
    string CourseName,
    long Fee,
    long Discount,
    long Payable);

public sealed record ReversalResponse(
    long Id,
    long Amount,
    string Reason,
    DateTime ReversedAtUtc);

public sealed record PaymentResponse(
    long Id,
    string ReceiptNumber,
    int BranchId,
    string BranchName,
    long Amount,
    DateTime ReceivedAtUtc,
    ReversalResponse? Reversal);

public sealed record StudentDetailResponse(
    int Id,
    string FullName,
    string Phone,
    int AdmissionBranchId,
    string AdmissionBranchName,
    int ProgramId,
    string ProgramName,
    decimal DiscountPercent,
    long TotalFee,
    long TotalDiscount,
    long TotalPayable,
    long TotalPaid,
    long Due,
    DateTime CreatedAtUtc,
    IReadOnlyList<EnrollmentCourseResponse> Courses,
    IReadOnlyList<PaymentResponse> Payments);

public sealed record PaymentCreatedResponse(
    long Id,
    string ReceiptNumber,
    long Amount,
    DateTime ReceivedAtUtc,
    long TotalPaid,
    long Due);

public sealed record ReversalCreatedResponse(
    long Id,
    long PaymentId,
    long Amount,
    string Reason,
    DateTime ReversedAtUtc);

public sealed record CollectionEntryResponse(
    string Type,
    string ReceiptNumber,
    string StudentName,
    long Amount,
    DateTime OccurredAtUtc,
    string? Reason);

public sealed record DailyCollectionResponse(
    int BranchId,
    string BranchName,
    DateOnly Date,
    long PaymentTotal,
    long ReversalTotal,
    long NetCollection,
    IReadOnlyList<CollectionEntryResponse> Entries);
