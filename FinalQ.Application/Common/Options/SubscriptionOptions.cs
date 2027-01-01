namespace FinalQ.Application.Common;

public class PlanLimits
{
    public int LecturesPerMonth { get; set; }
    public int SlidesPerFile { get; set; }
    public int QuestionsPerMonth { get; set; }
    public int MessagesPerDay { get; set; }
    public long StorageBytes { get; set; }
}

public class SubscriptionOptions
{
    public decimal PriceEgp { get; set; } = 400;
    public string PaymentInstructions { get; set; } = "";

    public PlanLimits Pro { get; set; } = new()
    {
        LecturesPerMonth = 30, SlidesPerFile = 60, QuestionsPerMonth = 500, MessagesPerDay = 200,
        StorageBytes = 2L * 1024 * 1024 * 1024
    };

    public PlanLimits Free { get; set; } = new()
    {
        LecturesPerMonth = 3, SlidesPerFile = 60, QuestionsPerMonth = 50, MessagesPerDay = 20,
        StorageBytes = 200L * 1024 * 1024
    };
}
