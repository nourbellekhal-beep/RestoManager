namespace RestoManager.Options;

public class RestaurantOptions
{
    public const string Section = "Restaurant";

    public decimal VatRate { get; set; } = 0.10m;

    public int AutoReadySeconds { get; set; } = 30;

    public int DelayMinutes { get; set; } = 5;

    public int LiveRefreshSeconds { get; set; } = 5;
}
