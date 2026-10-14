namespace BusinessManagement.Mobile.Models;

public class ExpenseCategoryLookupDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public class CreateExpenseDto
{
    public Guid BranchId { get; set; }
    public Guid ExpenseCategoryId { get; set; }
    public DateTime ExpenseDate { get; set; }
    public decimal Amount { get; set; }
    public int PaymentMethod { get; set; }
    public string Currency { get; set; } = "INR";
    public string? Payee { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? ReferenceNumber { get; set; }
}

public class ExpenseResultDto
{
    public Guid Id { get; set; }
    public string VoucherNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class BranchLookupItem
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
