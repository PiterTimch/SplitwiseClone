namespace SplitwiseClone.Domain.Entities;

public class Currency
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ICollection<Group> Groups { get; set; } = new List<Group>();
    public ICollection<Expense> OriginalExpenses { get; set; } = new List<Expense>();
    public ICollection<Expense> GroupExpenses { get; set; } = new List<Expense>();
}
