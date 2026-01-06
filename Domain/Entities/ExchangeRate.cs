namespace Domain.Entities;
public class ExchangeRate : BaseEntity<int>
{
    public string CurrencyCode { get; set; } = string.Empty;
    public DateTime RateDate { get; set; }
    public decimal BuyingRate { get; set; }

    /// <summary>
    /// CBN central rate - used for consistency in conversions
    /// </summary>
    public decimal CentralRate { get; set; }
    public decimal SellingRate { get; set; }
}
