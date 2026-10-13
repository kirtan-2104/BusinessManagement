using BusinessManagement.Finance.Core.DTOs;

namespace BusinessManagement.Finance.Core.Services;

public interface IGeneralLedgerService
{
    Task<AccountLedgerStatementDto> GetAccountLedgerStatementAsync(
        Guid accountId,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken ct = default);

    Task<TrialBalanceReportDto> GetTrialBalanceAsync(
        DateTime? asOfDate = null,
        CancellationToken ct = default);
}
