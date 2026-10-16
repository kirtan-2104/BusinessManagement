using BusinessManagement.Modules.Trade.DTOs;

namespace BusinessManagement.Modules.Trade.Services;

public interface ILetterOfCreditService
{
    Task<List<LetterOfCreditDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<LetterOfCreditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LetterOfCreditDto> CreateAsync(CreateLetterOfCreditRequest request, CancellationToken cancellationToken = default);
    Task<LetterOfCreditDto> IssueAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LetterOfCreditDto> UtilizeAsync(Guid id, UtilizeLetterOfCreditRequest request, CancellationToken cancellationToken = default);
    Task<LetterOfCreditDto> SettleAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LetterOfCreditDto> CancelAsync(Guid id, CancelLetterOfCreditRequest request, CancellationToken cancellationToken = default);
}
