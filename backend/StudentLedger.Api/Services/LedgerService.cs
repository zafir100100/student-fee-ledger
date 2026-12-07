using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using StudentLedger.Api.Contracts;
using StudentLedger.Api.Data;
using StudentLedger.Api.Domain;

namespace StudentLedger.Api.Services;

public sealed class LedgerService(
    LedgerDbContext db,
    CatalogCache catalogCache,
    ILogger<LedgerService> logger)
{
    private const long MaximumReceiptSequence = 9_999_999;
    private static readonly TimeZoneInfo BangladeshTimeZone = ResolveBangladeshTimeZone();

    public async Task<IReadOnlyList<BranchResponse>> GetBranchesAsync(CancellationToken cancellationToken)
    {
        var cached = await catalogCache.GetAsync<List<BranchResponse>>("catalog:branches", cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var branches = await db.Branches
            .AsNoTracking()
            .OrderBy(branch => branch.Name)
            .Select(branch => new BranchResponse(branch.Id, branch.Name, branch.BranchCode))
            .ToListAsync(cancellationToken);

        await catalogCache.SetAsync("catalog:branches", branches, cancellationToken);
        return branches;
    }

    public async Task<BranchResponse> CreateBranchAsync(
        CreateBranchRequest request,
        CancellationToken cancellationToken)
    {
        var name = RequireText(request.Name, "Branch name", 120);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        const string counterKey = "branch-code";
        var counter = await db.Counters
            .FromSqlInterpolated($"SELECT * FROM \"Counters\" WHERE \"Key\" = {counterKey} FOR UPDATE")
            .SingleAsync(cancellationToken);

        if (counter.Value >= 999)
        {
            throw new ApiException(StatusCodes.Status409Conflict,
                "The three-digit branch code capacity has been reached.");
        }

        counter.Value++;
        var branch = new Branch
        {
            Name = name,
            BranchCode = counter.Value.ToString("D3", CultureInfo.InvariantCulture),
            NextReceiptSequence = 1,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Branches.Add(branch);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await catalogCache.InvalidateCatalogAsync(cancellationToken);

        return new BranchResponse(branch.Id, branch.Name, branch.BranchCode);
    }

    public async Task<IReadOnlyList<ProgramResponse>> GetProgramsAsync(CancellationToken cancellationToken)
    {
        var cached = await catalogCache.GetAsync<List<ProgramResponse>>("catalog:programs", cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var programs = await db.Programs
            .AsNoTracking()
            .OrderBy(program => program.Name)
            .Select(program => new ProgramResponse(
                program.Id,
                program.Name,
                program.Description,
                program.Courses
                    .OrderBy(course => course.Id)
                    .Select(course => new CourseResponse(course.Id, course.Name, course.FeeAmount))
                    .ToList()))
            .ToListAsync(cancellationToken);

        await catalogCache.SetAsync("catalog:programs", programs, cancellationToken);
        return programs;
    }

    public async Task<ProgramResponse> CreateProgramAsync(
        CreateProgramRequest request,
        CancellationToken cancellationToken)
    {
        var name = RequireText(request.Name, "Program name", 180);
        var requestedCourses = request.Courses ?? [];
        if (requestedCourses.Count == 0)
        {
            throw new ApiException(StatusCodes.Status400BadRequest,
                "Add at least one course to the program.");
        }

        if (requestedCourses.Any(course => course.FeeAmount <= 0))
        {
            throw new ApiException(StatusCodes.Status400BadRequest,
                "Every course fee must be a positive whole amount in BDT.");
        }

        var program = new ProgramOffering
        {
            Name = name,
            Description = string.IsNullOrWhiteSpace(request.Description)
                ? null
                : request.Description.Trim(),
            Courses = requestedCourses.Select(course => new Course
            {
                Name = RequireText(course.Name, "Course name", 180),
                FeeAmount = course.FeeAmount,
                UpdatedAtUtc = DateTime.UtcNow
            }).ToList(),
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Programs.Add(program);
        await db.SaveChangesAsync(cancellationToken);
        await catalogCache.InvalidateCatalogAsync(cancellationToken);

        return new ProgramResponse(
            program.Id,
            program.Name,
            program.Description,
            program.Courses.Select(course => new CourseResponse(course.Id, course.Name, course.FeeAmount)).ToList());
    }

    public async Task<CourseResponse> UpdateCourseFeeAsync(
        int courseId,
        UpdateCourseFeeRequest request,
        CancellationToken cancellationToken)
    {
        if (request.FeeAmount <= 0)
        {
            throw new ApiException(StatusCodes.Status400BadRequest,
                "Course fee must be a positive whole amount in BDT.");
        }

        var course = await db.Courses.SingleOrDefaultAsync(item => item.Id == courseId, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "The selected course was not found.");

        course.FeeAmount = request.FeeAmount;
        course.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await catalogCache.RemoveAsync("catalog:programs", cancellationToken);

        return new CourseResponse(course.Id, course.Name, course.FeeAmount);
    }

    public async Task<StudentDetailResponse> CreateStudentAsync(
        CreateStudentRequest request,
        CancellationToken cancellationToken)
    {
        var fullName = RequireText(request.FullName, "Student name", 180);
        var phone = RequireText(request.Phone, "Mobile number", 40);

        var discountScale = (decimal.GetBits(request.DiscountPercent)[3] >> 16) & 0x7F;
        if (request.DiscountPercent is < 0 or > 100 || discountScale > 2)
        {
            throw new ApiException(StatusCodes.Status400BadRequest,
                "Discount must be between 0 and 100, with no more than two decimal places.");
        }

        if (request.CourseIds is null || request.CourseIds.Count == 0)
        {
            throw new ApiException(StatusCodes.Status400BadRequest,
                "Select at least one course for the student.");
        }

        var courseIds = request.CourseIds.Distinct().ToList();
        if (courseIds.Count != request.CourseIds.Count)
        {
            throw new ApiException(StatusCodes.Status400BadRequest,
                "A course cannot be selected more than once.");
        }

        var branchExists = await db.Branches.AnyAsync(
            branch => branch.Id == request.AdmissionBranchId,
            cancellationToken);
        if (!branchExists)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Select a valid admission branch.");
        }

        var program = await db.Programs
            .Include(item => item.Courses)
            .SingleOrDefaultAsync(item => item.Id == request.ProgramId, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status400BadRequest, "Select a valid program.");

        var selectedCourses = program.Courses
            .Where(course => courseIds.Contains(course.Id))
            .OrderBy(course => course.Id)
            .ToList();

        if (selectedCourses.Count != courseIds.Count)
        {
            throw new ApiException(StatusCodes.Status400BadRequest,
                "One or more selected courses do not belong to the chosen program.");
        }

        var feeInputs = selectedCourses
            .Select(course => (course.Id, course.Name, course.FeeAmount))
            .ToList();
        var totalFee = feeInputs.Sum(course => course.FeeAmount);
        var totalDiscount = FeeCalculator.CalculateTotalDiscount(totalFee, request.DiscountPercent);
        var allocations = FeeCalculator.AllocateDiscount(feeInputs, totalDiscount);

        var student = new Student
        {
            FullName = fullName,
            Phone = phone,
            AdmissionBranchId = request.AdmissionBranchId,
            ProgramOfferingId = program.Id,
            DiscountPercent = request.DiscountPercent,
            TotalFee = totalFee,
            TotalDiscount = totalDiscount,
            TotalPayable = totalFee - totalDiscount,
            CreatedAtUtc = DateTime.UtcNow,
            Courses = allocations.Select(allocation => new EnrollmentCourse
            {
                CourseId = allocation.CourseId,
                CourseNameSnapshot = allocation.CourseName,
                FeeSnapshot = allocation.Fee,
                DiscountSnapshot = allocation.Discount,
                PayableSnapshot = allocation.Payable
            }).ToList()
        };

        db.Students.Add(student);
        await db.SaveChangesAsync(cancellationToken);

        return await GetStudentDetailAsync(student.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<StudentListResponse>> GetStudentsAsync(
        string? search,
        CancellationToken cancellationToken)
    {
        var query = db.Students.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            var normalizedTerm = term.ToLowerInvariant();
            query = query.Where(student => student.FullName.ToLower().Contains(normalizedTerm)
                                           || student.Phone.ToLower().Contains(normalizedTerm));
        }

        return await query
            .OrderByDescending(student => student.CreatedAtUtc)
            .Select(student => new StudentListResponse(
                student.Id,
                student.FullName,
                student.Phone,
                student.AdmissionBranchId,
                student.AdmissionBranch.Name,
                student.ProgramOfferingId,
                student.Program.Name,
                student.TotalPayable,
                db.Payments
                    .Where(payment => payment.StudentId == student.Id
                                      && !db.PaymentReversals.Any(reversal => reversal.PaymentId == payment.Id))
                    .Select(payment => (long?)payment.Amount)
                    .Sum() ?? 0,
                student.TotalPayable - (db.Payments
                    .Where(payment => payment.StudentId == student.Id
                                      && !db.PaymentReversals.Any(reversal => reversal.PaymentId == payment.Id))
                    .Select(payment => (long?)payment.Amount)
                    .Sum() ?? 0),
                student.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<StudentDetailResponse> GetStudentDetailAsync(
        int studentId,
        CancellationToken cancellationToken)
    {
        var student = await db.Students
            .AsNoTracking()
            .AsSplitQuery()
            .Include(item => item.AdmissionBranch)
            .Include(item => item.Program)
            .Include(item => item.Courses)
            .Include(item => item.Payments)
                .ThenInclude(payment => payment.Branch)
            .Include(item => item.Payments)
                .ThenInclude(payment => payment.Reversal)
            .SingleOrDefaultAsync(item => item.Id == studentId, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "The student was not found.");

        var totalPaid = student.Payments
            .Where(payment => payment.Reversal is null)
            .Sum(payment => payment.Amount);

        return new StudentDetailResponse(
            student.Id,
            student.FullName,
            student.Phone,
            student.AdmissionBranchId,
            student.AdmissionBranch.Name,
            student.ProgramOfferingId,
            student.Program.Name,
            student.DiscountPercent,
            student.TotalFee,
            student.TotalDiscount,
            student.TotalPayable,
            totalPaid,
            student.TotalPayable - totalPaid,
            student.CreatedAtUtc,
            student.Courses
                .OrderBy(course => course.Id)
                .Select(course => new EnrollmentCourseResponse(
                    course.CourseId,
                    course.CourseNameSnapshot,
                    course.FeeSnapshot,
                    course.DiscountSnapshot,
                    course.PayableSnapshot))
                .ToList(),
            student.Payments
                .OrderByDescending(payment => payment.ReceivedAtUtc)
                .ThenByDescending(payment => payment.Id)
                .Select(payment => new PaymentResponse(
                    payment.Id,
                    payment.ReceiptNumber,
                    payment.BranchId,
                    payment.Branch.Name,
                    payment.Amount,
                    payment.ReceivedAtUtc,
                    payment.Reversal is null
                        ? null
                        : new ReversalResponse(
                            payment.Reversal.Id,
                            payment.Reversal.Amount,
                            payment.Reversal.Reason,
                            payment.Reversal.ReversedAtUtc)))
                .ToList());
    }

    public async Task<PaymentCreatedResponse> CreatePaymentAsync(
        int studentId,
        CreatePaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Amount <= 0)
        {
            throw new ApiException(StatusCodes.Status400BadRequest,
                "Payment amount must be a positive whole amount in BDT.");
        }

        var receivedAtUtc = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(request.ReceivedAt))
        {
            var timestamp = request.ReceivedAt.Trim();
            var hasExplicitOffset = timestamp.EndsWith("Z", StringComparison.OrdinalIgnoreCase)
                                    || Regex.IsMatch(timestamp, @"[+-]\d{2}:\d{2}$", RegexOptions.CultureInvariant);
            if (!hasExplicitOffset
                || !DateTimeOffset.TryParse(timestamp, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTimestamp))
            {
                throw new ApiException(StatusCodes.Status400BadRequest,
                    "Received time must be an ISO-8601 timestamp with a timezone offset, such as +06:00 or Z.");
            }

            receivedAtUtc = parsedTimestamp.UtcDateTime;
        }

        if (receivedAtUtc > DateTime.UtcNow)
        {
            throw new ApiException(StatusCodes.Status400BadRequest,
                "Payment received time cannot be in the future.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        var student = await LockStudentAsync(studentId, cancellationToken);
        var totalPaid = await db.Payments
            .Where(payment => payment.StudentId == studentId
                              && !db.PaymentReversals.Any(reversal => reversal.PaymentId == payment.Id))
            .Select(payment => (long?)payment.Amount)
            .SumAsync(cancellationToken) ?? 0;
        var due = student.TotalPayable - totalPaid;

        if (request.Amount > due)
        {
            throw new ApiException(StatusCodes.Status422UnprocessableEntity,
                $"Payment exceeds the current due. The remaining due is {due:N0} BDT.");
        }

        var branch = await db.Branches
            .FromSqlInterpolated($"SELECT * FROM \"Branches\" WHERE \"Id\" = {request.BranchId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ApiException(StatusCodes.Status400BadRequest, "Select a valid cashier branch.");

        if (branch.NextReceiptSequence > MaximumReceiptSequence)
        {
            throw new ApiException(StatusCodes.Status409Conflict,
                "This branch has reached its receipt-number capacity.");
        }

        var receiptNumber = string.Concat(
            branch.BranchCode,
            branch.NextReceiptSequence.ToString("D7", CultureInfo.InvariantCulture));
        branch.NextReceiptSequence++;

        var payment = new Payment
        {
            StudentId = studentId,
            BranchId = branch.Id,
            ReceiptNumber = receiptNumber,
            Amount = request.Amount,
            ReceivedAtUtc = DateTime.SpecifyKind(receivedAtUtc, DateTimeKind.Utc),
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Payments.Add(payment);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Payment {PaymentId} with receipt {ReceiptNumber} recorded for student {StudentId} at branch {BranchId}.",
            payment.Id,
            payment.ReceiptNumber,
            studentId,
            branch.Id);

        return new PaymentCreatedResponse(
            payment.Id,
            payment.ReceiptNumber,
            payment.Amount,
            payment.ReceivedAtUtc,
            totalPaid + payment.Amount,
            due - payment.Amount);
    }

    public async Task<ReversalCreatedResponse> ReversePaymentAsync(
        long paymentId,
        ReversePaymentRequest request,
        CancellationToken cancellationToken)
    {
        var reason = RequireText(request.Reason, "Reversal reason", 500);
        var paymentReference = await db.Payments
            .AsNoTracking()
            .Where(payment => payment.Id == paymentId)
            .Select(payment => new { payment.StudentId })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "The payment was not found.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        await LockStudentAsync(paymentReference.StudentId, cancellationToken);

        var payment = await db.Payments
            .FromSqlInterpolated($"SELECT * FROM \"Payments\" WHERE \"Id\" = {paymentId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "The payment was not found.");

        var alreadyReversed = await db.PaymentReversals
            .AnyAsync(reversal => reversal.PaymentId == paymentId, cancellationToken);
        if (alreadyReversed)
        {
            throw new ApiException(StatusCodes.Status409Conflict,
                "This payment has already been reversed.");
        }

        var reversal = new PaymentReversal
        {
            PaymentId = payment.Id,
            Amount = payment.Amount,
            Reason = reason,
            ReversedAtUtc = DateTime.UtcNow
        };

        db.PaymentReversals.Add(reversal);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Payment {PaymentId} with receipt {ReceiptNumber} reversed for student {StudentId}.",
            payment.Id,
            payment.ReceiptNumber,
            paymentReference.StudentId);

        return new ReversalCreatedResponse(
            reversal.Id,
            reversal.PaymentId,
            reversal.Amount,
            reversal.Reason,
            reversal.ReversedAtUtc);
    }

    public async Task<DailyCollectionResponse> GetDailyCollectionAsync(
        int branchId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var branch = await db.Branches
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == branchId, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "The branch was not found.");

        var localStart = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        var localEnd = localStart.AddDays(1);
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(localStart, BangladeshTimeZone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(localEnd, BangladeshTimeZone);

        var payments = await db.Payments
            .AsNoTracking()
            .Include(payment => payment.Student)
            .Where(payment => payment.BranchId == branchId
                              && payment.ReceivedAtUtc >= startUtc
                              && payment.ReceivedAtUtc < endUtc)
            .Select(payment => new CollectionEntryResponse(
                "Payment",
                payment.ReceiptNumber,
                payment.Student.FullName,
                payment.Amount,
                payment.ReceivedAtUtc,
                null))
            .ToListAsync(cancellationToken);

        var reversals = await db.PaymentReversals
            .AsNoTracking()
            .Include(reversal => reversal.Payment)
                .ThenInclude(payment => payment.Student)
            .Where(reversal => reversal.Payment.BranchId == branchId
                               && reversal.ReversedAtUtc >= startUtc
                               && reversal.ReversedAtUtc < endUtc)
            .Select(reversal => new CollectionEntryResponse(
                "Reversal",
                reversal.Payment.ReceiptNumber,
                reversal.Payment.Student.FullName,
                reversal.Amount,
                reversal.ReversedAtUtc,
                reversal.Reason))
            .ToListAsync(cancellationToken);

        var entries = payments
            .Concat(reversals)
            .OrderBy(entry => entry.OccurredAtUtc)
            .ThenBy(entry => entry.Type)
            .ToList();
        var paymentTotal = payments.Sum(entry => entry.Amount);
        var reversalTotal = reversals.Sum(entry => entry.Amount);

        return new DailyCollectionResponse(
            branch.Id,
            branch.Name,
            date,
            paymentTotal,
            reversalTotal,
            paymentTotal - reversalTotal,
            entries);
    }

    private async Task<Student> LockStudentAsync(int studentId, CancellationToken cancellationToken)
    {
        return await db.Students
            .FromSqlInterpolated($"SELECT * FROM \"Students\" WHERE \"Id\" = {studentId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "The student was not found.");
    }

    private static string RequireText(string? value, string fieldName, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, $"{fieldName} is required.");
        }

        if (trimmed.Length > maxLength)
        {
            throw new ApiException(StatusCodes.Status400BadRequest,
                $"{fieldName} cannot be longer than {maxLength} characters.");
        }

        return trimmed;
    }

    private static TimeZoneInfo ResolveBangladeshTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.CreateCustomTimeZone("Asia/Dhaka", TimeSpan.FromHours(6),
                "Bangladesh Standard Time", "Bangladesh Standard Time");
        }
    }
}
