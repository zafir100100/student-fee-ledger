using Xunit;
using StudentLedger.Api.Services;

namespace StudentLedger.Tests;

public sealed class FeeCalculatorTests
{
    [Theory]
    [InlineData(100L, 87.5, 88L)]
    [InlineData(1000L, 15.0, 150L)]
    [InlineData(999L, 10.0, 100L)]
    [InlineData(100L, 0.0, 0L)]
    [InlineData(100L, 100.0, 100L)]
    public void CalculateTotalDiscount_UsesWholeTakaMidpointRounding(
        long totalFee,
        double discountPercent,
        long expected)
    {
        var actual = FeeCalculator.CalculateTotalDiscount(totalFee, (decimal)discountPercent);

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
        Assert.Equal(10L, allocations.Sum(item => item.Discount));
        Assert.Equal(290L, allocations.Sum(item => item.Payable));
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

        Assert.All(allocations, item => Assert.Equal(0L, item.Discount));
        Assert.Equal(400L, allocations.Sum(item => item.Payable));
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

        Assert.Equal(400L, allocations.Sum(item => item.Discount));
        Assert.Equal(0L, allocations.Sum(item => item.Payable));
    }
}
