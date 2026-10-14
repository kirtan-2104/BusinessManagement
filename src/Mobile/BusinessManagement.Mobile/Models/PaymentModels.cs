namespace BusinessManagement.Mobile.Models;

public enum MobilePaymentMethod
{
    BankTransfer = 1,
    Cash = 2,
    Cheque = 3,
    UPI = 4,
    Card = 5
}

public class CreateCustomerReceiptDto
{
    public Guid BranchId { get; set; }
    public Guid CustomerId { get; set; }
    public DateTime ReceiptDate { get; set; }
    public decimal Amount { get; set; }
    public int PaymentMethod { get; set; }
    public string Currency { get; set; } = "INR";
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
}

public class CustomerReceiptResultDto
{
    public Guid Id { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal AllocatedAmount { get; set; }
    public decimal UnallocatedAmount { get; set; }
}
