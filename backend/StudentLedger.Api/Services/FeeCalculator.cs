using System.Numerics;

namespace StudentLedger.Api.Services;

public sealed record CourseFeeAllocation(int CourseId, string CourseName, long Fee, long Discount, long Payable);

public static class FeeCalculator
{
    public static long CalculateTotalDiscount(long totalFee, decimal discountPercent)
    {
        if (totalFee < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalFee));
        }

        if (discountPercent is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(discountPercent));
        }

        return checked((long)decimal.Round(totalFee * discountPercent / 100m, 0, MidpointRounding.AwayFromZero));
    }

    public static IReadOnlyList<CourseFeeAllocation> AllocateDiscount(
        IReadOnlyList<(int CourseId, string CourseName, long Fee)> courses,
        long totalDiscount)
    {
        if (courses.Count == 0)
        {
            throw new ArgumentException("At least one course is required.", nameof(courses));
        }

        var totalFee = courses.Sum(course => course.Fee);
        if (totalFee <= 0 || totalDiscount < 0 || totalDiscount > totalFee)
        {
            throw new ArgumentOutOfRangeException(nameof(totalDiscount));
        }

        var shares = courses.Select((course, index) =>
        {
            var numerator = new BigInteger(totalDiscount) * course.Fee;
            return new
            {
                Course = course,
                Index = index,
                Discount = (long)(numerator / totalFee),
                Remainder = numerator % totalFee
            };
        }).ToList();

        var unallocated = totalDiscount - shares.Sum(share => share.Discount);
        var bonusIndexes = shares
            .OrderByDescending(share => share.Remainder)
            .ThenBy(share => share.Index)
            .Take(checked((int)unallocated))
            .Select(share => share.Index)
            .ToHashSet();

        return shares.Select(share =>
        {
            var discount = share.Discount + (bonusIndexes.Contains(share.Index) ? 1 : 0);
            return new CourseFeeAllocation(
                share.Course.CourseId,
                share.Course.CourseName,
                share.Course.Fee,
                discount,
                share.Course.Fee - discount);
        }).ToList();
    }
}
