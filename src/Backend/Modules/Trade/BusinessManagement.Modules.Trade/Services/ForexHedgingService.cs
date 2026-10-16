using BusinessManagement.Modules.Trade.DTOs;
using BusinessManagement.Modules.Trade.Entities;
using BusinessManagement.Modules.Trade.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Trade.Services;

public class ForexHedgingService : IForexHedgingService
{
    private readonly TradeDbContext _context;

    public ForexHedgingService(TradeDbContext context)
    {
        _context = context;
    }

    public async Task<List<ForexContractDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await _context.ForexContracts
            .OrderByDescending(x => x.CreatedUtc)
            .ToListAsync(cancellationToken);

        return entities.Select(MapToDto).ToList();
    }

    public async Task<ForexContractDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ForexContracts
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity is null ? null : MapToDto(entity);
    }

    public async Task<ForexContractDto> CreateAsync(CreateForexContractRequest request, CancellationToken cancellationToken = default)
    {
        var entity = new ForexContract
        {
            TenantId = _context.CurrentTenantId,
            ContractReference = request.ContractReference,
            Type = request.Type,
            BaseCurrency = request.BaseCurrency,
            QuoteCurrency = request.QuoteCurrency,
            NotionalAmount = Math.Round(request.NotionalAmount, 2, MidpointRounding.AwayFromZero),
            ContractExchangeRate = request.ContractExchangeRate,
            ValueDate = request.ValueDate,
            CurrentMarketSpotRate = request.ContractExchangeRate,
            UnrealizedGainLoss = 0m,
            RealizedGainLoss = 0m,
            IsSettled = false,
            LetterOfCreditId = request.LetterOfCreditId,
            CreatedUtc = DateTime.UtcNow
        };

        _context.ForexContracts.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<ForexContractDto> RevalueAsync(Guid id, RevalueForexContractRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ForexContracts
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Forex contract {id} not found");

        entity.RevalueMarkToMarket(request.MarketSpotRate);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<ForexContractDto> SettleAsync(Guid id, SettleForexContractRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ForexContracts
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Forex contract {id} not found");

        entity.Settle(request.FinalSettlementRate, request.SettledDate);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    private static ForexContractDto MapToDto(ForexContract f)
    {
        return new ForexContractDto(
            f.Id,
            f.ContractReference,
            f.Type,
            f.BaseCurrency,
            f.QuoteCurrency,
            f.NotionalAmount,
            f.ContractExchangeRate,
            f.ValueDate,
            f.CurrentMarketSpotRate,
            f.UnrealizedGainLoss,
            f.RealizedGainLoss,
            f.IsSettled,
            f.SettledDate,
            f.LetterOfCreditId,
            f.CreatedUtc);
    }
}
