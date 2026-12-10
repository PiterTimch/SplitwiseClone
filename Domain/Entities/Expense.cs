namespace SplitwiseClone.Domain.Entities;

using SplitwiseClone.Domain.Abstractions;

public class Expense : IEntity<int>
{
    public int Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal TotalCost { get; set; }
    public decimal OriginalAmount { get; set; }
    public string OriginalCurrencyCode { get; set; } = string.Empty;
    public Currency? OriginalCurrency { get; set; }
    public decimal ExchangeRate { get; set; }
    public string GroupCurrencyCode { get; set; } = string.Empty;
    public Currency? GroupCurrency { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public int? GroupId { get; set; }
    public Group? Group { get; set; }
    public int CreatedByUserId { get; set; }
    public ApplicationUser? CreatedByUser { get; set; }
    public bool IsPayment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? ReceiptKey { get; set; }
    public string? ReceiptContentType { get; set; }
    public string? ReceiptFileName { get; set; }

    public ICollection<ExpenseSplit> Splits { get; set; } = new List<ExpenseSplit>();
}
