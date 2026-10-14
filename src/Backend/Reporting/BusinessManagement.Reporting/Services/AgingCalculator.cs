namespace BusinessManagement.Reporting.Services;

public static class AgingCalculator
{
    public const string BucketCurrent = "Current";
    public const string BucketDays1To30 = "Days1To30";
    public const string BucketDays31To60 = "Days31To60";
    public const string BucketDays61To90 = "Days61To90";
    public const string BucketDays90Plus = "Days90Plus";

    public static int CalculateDaysPastDue(DateTime dueDate, DateTime asOfDate)
    {
        return (asOfDate.Date - dueDate.Date).Days;
    }

    public static string GetAgingBucket(DateTime dueDate, DateTime asOfDate)
    {
        int daysPastDue = CalculateDaysPastDue(dueDate, asOfDate);
        return GetAgingBucket(daysPastDue);
    }

    public static string GetAgingBucket(int daysPastDue)
    {
        if (daysPastDue <= 0)
            return BucketCurrent;
        if (daysPastDue <= 30)
            return BucketDays1To30;
        if (daysPastDue <= 60)
            return BucketDays31To60;
        if (daysPastDue <= 90)
            return BucketDays61To90;
        return BucketDays90Plus;
    }
}
