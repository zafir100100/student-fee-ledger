using Microsoft.EntityFrameworkCore;
using StudentLedger.Api.Contracts;
using StudentLedger.Api.Data;
using StudentLedger.Api.Middleware;
using StudentLedger.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                       ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");
var redisConnection = builder.Configuration["Redis:ConnectionString"] ?? "localhost:6379";

builder.Services.AddDbContext<LedgerDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddStackExchangeRedisCache(options => options.Configuration = redisConnection);
builder.Services.AddScoped<CatalogCache>();
builder.Services.AddScoped<LedgerService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var allowedOrigins = (builder.Configuration["Cors:AllowedOrigins"] ?? "http://localhost:3000")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseMiddleware<ApiExceptionMiddleware>();
app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/health", async (LedgerDbContext db, CancellationToken cancellationToken) =>
{
    if (await db.Database.CanConnectAsync(cancellationToken))
    {
        return (IResult)Results.Ok(new { status = "ok" });
    }

    return Results.Problem("Database is unavailable.", statusCode: StatusCodes.Status503ServiceUnavailable);
});

var branches = app.MapGroup("/branches");
branches.MapGet("", async (LedgerService service, CancellationToken cancellationToken) =>
    Results.Ok(await service.GetBranchesAsync(cancellationToken)));
branches.MapPost("", async (
    CreateBranchRequest request,
    LedgerService service,
    CancellationToken cancellationToken) =>
    Results.Created("/branches", await service.CreateBranchAsync(request, cancellationToken)));
branches.MapGet("/{branchId:int}/collections", async (
    int branchId,
    DateOnly date,
    LedgerService service,
    CancellationToken cancellationToken) =>
    Results.Ok(await service.GetDailyCollectionAsync(branchId, date, cancellationToken)));

var programs = app.MapGroup("/programs");
programs.MapGet("", async (LedgerService service, CancellationToken cancellationToken) =>
    Results.Ok(await service.GetProgramsAsync(cancellationToken)));
programs.MapPost("", async (
    CreateProgramRequest request,
    LedgerService service,
    CancellationToken cancellationToken) =>
    Results.Created("/programs", await service.CreateProgramAsync(request, cancellationToken)));

app.MapPatch("/courses/{courseId:int}", async (
    int courseId,
    UpdateCourseFeeRequest request,
    LedgerService service,
    CancellationToken cancellationToken) =>
    Results.Ok(await service.UpdateCourseFeeAsync(courseId, request, cancellationToken)));

var students = app.MapGroup("/students");
students.MapGet("", async (
    string? search,
    LedgerService service,
    CancellationToken cancellationToken) =>
    Results.Ok(await service.GetStudentsAsync(search, cancellationToken)));
students.MapPost("", async (
    CreateStudentRequest request,
    LedgerService service,
    CancellationToken cancellationToken) =>
{
    var student = await service.CreateStudentAsync(request, cancellationToken);
    return Results.Created($"/students/{student.Id}", student);
});
students.MapGet("/{studentId:int}", async (
    int studentId,
    LedgerService service,
    CancellationToken cancellationToken) =>
    Results.Ok(await service.GetStudentDetailAsync(studentId, cancellationToken)));
students.MapPost("/{studentId:int}/payments", async (
    int studentId,
    CreatePaymentRequest request,
    LedgerService service,
    CancellationToken cancellationToken) =>
    Results.Created($"/students/{studentId}/payments",
        await service.CreatePaymentAsync(studentId, request, cancellationToken)));

app.MapPost("/payments/{paymentId:long}/reversal", async (
    long paymentId,
    ReversePaymentRequest request,
    LedgerService service,
    CancellationToken cancellationToken) =>
    Results.Created($"/payments/{paymentId}/reversal",
        await service.ReversePaymentAsync(paymentId, request, cancellationToken)));

await DatabaseInitializer.InitializeAsync(app.Services);
app.Run();

public partial class Program { }
