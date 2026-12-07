const moneyFormatter = new Intl.NumberFormat('en-BD', {
  maximumFractionDigits: 0,
});

const dateTimeFormatter = new Intl.DateTimeFormat('en-GB', {
  timeZone: 'Asia/Dhaka',
  day: '2-digit',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
  hour12: true,
});

export const formatMoney = (amount) => `৳${moneyFormatter.format(Number(amount || 0))}`;

export const formatBangladeshDateTime = (value) => {
  if (!value) return '—';
  return dateTimeFormatter.format(new Date(value));
};

export const bangladeshToday = () => new Intl.DateTimeFormat('en-CA', {
  timeZone: 'Asia/Dhaka',
}).format(new Date());

export const toBangladeshOffsetIso = (localDateTimeValue) => {
  if (!localDateTimeValue) return null;
  return `${localDateTimeValue}:00+06:00`;
};

export const calculateDiscount = (totalFee, discountPercent) => {
  const numericPercent = Number(discountPercent);
  if (!Number.isFinite(numericPercent) || numericPercent < 0 || numericPercent > 100) {
    return 0;
  }

  const basisPoints = Math.round(numericPercent * 100);
  return Math.floor((totalFee * basisPoints) / 10000 + 0.5);
};

export const allocateCourseDiscount = (courses, totalDiscount) => {
  const totalFee = courses.reduce((sum, course) => sum + Number(course.feeAmount), 0);
  if (!courses.length || !totalFee) return [];

  const shares = courses.map((course, index) => {
    const numerator = totalDiscount * Number(course.feeAmount);
    return {
      course,
      index,
      discount: Math.floor(numerator / totalFee),
      remainder: numerator % totalFee,
    };
  });

  let remaining = totalDiscount - shares.reduce((sum, share) => sum + share.discount, 0);
  const ranked = [...shares].sort((a, b) => b.remainder - a.remainder || a.index - b.index);
  const bonusIndexes = new Set(ranked.slice(0, remaining).map((share) => share.index));

  return shares.map((share) => {
    const discount = share.discount + (bonusIndexes.has(share.index) ? 1 : 0);
    return {
      ...share.course,
      discount,
      payable: Number(share.course.feeAmount) - discount,
    };
  });
};
