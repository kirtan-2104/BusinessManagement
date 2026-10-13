using BusinessManagement.Finance.Core.DTOs;
using BusinessManagement.Finance.Core.Entities;

namespace BusinessManagement.Finance.Core.Services;

public interface IAccountService
{
    Task<IReadOnlyList<AccountDto>> GetAccountsAsync(
        AccountClassification? classification = null,
        bool activeOnly = false,
        CancellationToken ct = default);

    Task<IReadOnlyList<AccountTreeNodeDto>> GetAccountTreeAsync(CancellationToken ct = default);

    Task<AccountDto?> GetAccountByIdAsync(Guid id, CancellationToken ct = default);

    Task<AccountDto?> GetAccountByCodeAsync(string code, CancellationToken ct = default);

    Task<AccountDto> CreateAccountAsync(CreateAccountDto dto, CancellationToken ct = default);

    Task<AccountDto> UpdateAccountAsync(Guid id, UpdateAccountDto dto, CancellationToken ct = default);

    Task<bool> DeactivateAccountAsync(Guid id, CancellationToken ct = default);

    Task<bool> ActivateAccountAsync(Guid id, CancellationToken ct = default);

    Task SeedStandardAccountsIfEmptyAsync(CancellationToken ct = default);
}
