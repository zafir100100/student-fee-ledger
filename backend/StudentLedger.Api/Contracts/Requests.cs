namespace StudentLedger.Api.Contracts;

public sealed record CreateBranchRequest(string Name);

public sealed record CreateProgramRequest(
    string Name,
    string? Description,
    List<CreateCourseRequest> Courses);

public sealed record CreateCourseRequest(string Name, long FeeAmount);

public sealed record UpdateCourseFeeRequest(long FeeAmount);

public sealed record CreateStudentRequest(
    string FullName,
    string Phone,
    int AdmissionBranchId,
    int ProgramId,
    List<int> CourseIds,
    decimal DiscountPercent);

public sealed record CreatePaymentRequest(
    int BranchId,
    long Amount,
    DateTimeOffset? ReceivedAt);

public sealed record ReversePaymentRequest(string Reason);
