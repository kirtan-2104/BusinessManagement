using BusinessManagement.Modules.Retail.DTOs;

namespace BusinessManagement.Modules.Retail.Services;

public interface IPosTransactionService
{
    Task<PosTransactionDto> CheckoutAsync(CheckoutRequest request, CancellationToken cancellationToken = default);
    Task<PosTransactionDto?> GetTransactionByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PosTransactionDto?> GetTransactionByReceiptAsync(string receiptNumber, CancellationToken cancellationToken = default);
    Task<List<PosTransactionDto>> GetShiftTransactionsAsync(Guid shiftId, CancellationToken cancellationToken = default);
    Task<PosTransactionDto> VoidTransactionAsync(Guid transactionId, VoidTransactionRequest request, CancellationToken cancellationToken = default);
}
