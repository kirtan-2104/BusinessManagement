using BusinessManagement.Modules.Trade.DTOs;
using BusinessManagement.Modules.Trade.Entities;
using BusinessManagement.Modules.Trade.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Trade.Services;

public class LetterOfCreditService : ILetterOfCreditService
{
    private readonly TradeDbContext _context;

    public LetterOfCreditService(TradeDbContext context)
    {
        _context = context;
    }

    public async Task<List<LetterOfCreditDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await _context.LettersOfCredit
            .OrderByDescending(x => x.CreatedUtc)
            .ToListAsync(cancellationToken);

        return entities.Select(MapToDto).ToList();
    }

    public async Task<LetterOfCreditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.LettersOfCredit
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity is null ? null : MapToDto(entity);
    }

    public async Task<LetterOfCreditDto> CreateAsync(CreateLetterOfCreditRequest request, CancellationToken cancellationToken = default)
    {
        var entity = new LetterOfCredit
        {
            TenantId = _context.CurrentTenantId,
            LCNumber = request.LCNumber,
            Direction = request.Direction,
            IssueDate = request.IssueDate,
            ExpiryDate = request.ExpiryDate,
            IssuingBank = request.IssuingBank,
            AdvisingBank = request.AdvisingBank,
            ApplicantPartyId = request.ApplicantPartyId,
            ApplicantName = request.ApplicantName,
            BeneficiaryPartyId = request.BeneficiaryPartyId,
            BeneficiaryName = request.BeneficiaryName,
            Currency = request.Currency,
            Amount = Math.Round(request.Amount, 2, MidpointRounding.AwayFromZero),
            UtilizedAmount = 0m,
            Status = LetterOfCreditStatus.Draft,
            TenorDays = request.TenorDays,
            IsRevolving = request.IsRevolving,
            TermsAndConditions = request.TermsAndConditions,
            CreatedUtc = DateTime.UtcNow
        };

        _context.LettersOfCredit.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<LetterOfCreditDto> IssueAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.LettersOfCredit
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Letter of credit {id} not found");

        entity.Issue();
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<LetterOfCreditDto> UtilizeAsync(Guid id, UtilizeLetterOfCreditRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.LettersOfCredit
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Letter of credit {id} not found");

        entity.Utilize(request.DrawingAmount);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<LetterOfCreditDto> SettleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.LettersOfCredit
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Letter of credit {id} not found");

        entity.Settle();
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<LetterOfCreditDto> CancelAsync(Guid id, CancelLetterOfCreditRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.LettersOfCredit
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Letter of credit {id} not found");

        entity.Cancel(request.Reason);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    private static LetterOfCreditDto MapToDto(LetterOfCredit lc)
    {
        return new LetterOfCreditDto(
            lc.Id,
            lc.LCNumber,
            lc.Direction,
            lc.IssueDate,
            lc.ExpiryDate,
            lc.IssuingBank,
            lc.AdvisingBank,
            lc.ApplicantPartyId,
            lc.ApplicantName,
            lc.BeneficiaryPartyId,
            lc.BeneficiaryName,
            lc.Currency,
            lc.Amount,
            lc.UtilizedAmount,
            lc.RemainingAmount,
            lc.Status,
            lc.TenorDays,
            lc.IsRevolving,
            lc.TermsAndConditions,
            lc.CreatedUtc);
    }
}
