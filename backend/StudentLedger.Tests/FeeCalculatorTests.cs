using Xunit;
using StudentLedger.Api.Services;

namespace StudentLedger.Tests;

public sealed class FeeCalculatorTests
{
    [Theory]
    [InlineData(100, 87.5, 88)]
    [InlineData(1000, 15, 150)]
    [InlineData(999, 10, 100)]
    [InlineData(100, 0, 0)]
    [InlineData(100, 100, 100)]
    public void CalculateTotalDiscount_UsesWholeTakaMidpointRounding(
        long totalFee,
        decimal discountPercent,
        long expected)
    {
        var actual = FeeCalculator.CalculateTotalDiscount(totalFee, discountPercent);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void AllocateDiscount_DistributesRemainderAndPreservesGrandTotal()
    {
        var courses = new List<(int CourseId, string CourseName, long Fee)>
        {
            (1, "Frontend", 100),
            (2, "Backend", 100),
            (3, "Database", 100)
        };

        var allocations = FeeCalculator.AllocateDiscount(courses, 10);

        Assert.Equal(new long[] { 4, 3, 3 }, allocations.Select(item => item.Discount));
        Assert.Equal(10, allocations.Sum(item => item.Discount));
        Assert.Equal(290, allocations.Sum(item => item.Payable));
    }

    [Fact]
    public void AllocateDiscount_HandlesNoDiscount()
    {
        var courses = new List<(int CourseId, string CourseName, long Fee)>
        {
            (1, "Frontend", 125),
            (2, "Backend", 275)
        };

        var allocations = FeeCalculator.AllocateDiscount(courses, 0);

        Assert.All(allocations, item => Assert.Equal(0, item.Discount));
        Assert.Equal(400, allocations.Sum(item => item.Payable));
    }

    [Fact]
    public void AllocateDiscount_HandlesFullDiscount()
    {
        var courses = new List<(int CourseId, string CourseName, long Fee)>
        {
            (1, "Frontend", 125),
            (2, "Backend", 275)
        };

        var allocations = FeeCalculator.AllocateDiscount(courses, 400);

        Assert.Equal(400, allocations.Sum(item => item.Discount));
        Assert.Equal(0, allocations.Sum(item => item.Payable));
    }
}
