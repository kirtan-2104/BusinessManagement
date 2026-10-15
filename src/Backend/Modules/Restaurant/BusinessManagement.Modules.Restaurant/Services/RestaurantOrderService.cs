using BusinessManagement.Modules.Restaurant.DTOs;
using BusinessManagement.Modules.Restaurant.Entities;
using BusinessManagement.Modules.Restaurant.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Restaurant.Services;

public class RestaurantOrderService : IRestaurantOrderService
{
    private readonly RestaurantDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public RestaurantOrderService(
        RestaurantDbContext dbContext,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<RestaurantOrderDto>> GetOrdersAsync(RestaurantOrderStatus? status = null, Guid? tableId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.RestaurantOrders
            .Include(o => o.Items)
            .Include(o => o.Kots)
                .ThenInclude(k => k.Items)
            .AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        if (tableId.HasValue)
        {
            query = query.Where(o => o.TableId == tableId.Value);
        }

        var orders = await query.OrderByDescending(o => o.PlacedAt).ToListAsync(cancellationToken);
        return orders.Select(MapToDto).ToList();
    }

    public async Task<RestaurantOrderDto> GetOrderByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.RestaurantOrders
            .Include(o => o.Items)
            .Include(o => o.Kots)
                .ThenInclude(k => k.Items)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Restaurant order with ID {id} was not found.");

        return MapToDto(order);
    }

    public async Task<RestaurantOrderDto> CreateOrderAsync(CreateRestaurantOrderRequest request, CancellationToken cancellationToken = default)
    {
        string? tableNumber = null;
        DiningTable? table = null;

        if (request.TableId.HasValue)
        {
            table = await _dbContext.DiningTables.FindAsync(new object[] { request.TableId.Value }, cancellationToken)
                ?? throw new NotFoundException($"Table with ID {request.TableId.Value} was not found.");

            tableNumber = table.TableNumber;
        }

        var count = await _dbContext.RestaurantOrders.CountAsync(cancellationToken);
        var orderNumber = $"RO-{DateTime.UtcNow:yyyyMM}-{count + 1:D4}";
        var serverUserId = _currentUserContext.UserId ?? Guid.NewGuid();

        var order = new RestaurantOrder(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            orderNumber,
            request.OrderType,
            request.TableId,
            tableNumber,
            request.GuestCount,
            serverUserId,
            _currentUserContext.FullName ?? "Staff",
            request.CustomerName,
            request.CustomerPhone,
            request.Notes
        );

        if (table != null)
        {
            table.Occupy(order.Id);
        }

        _dbContext.RestaurantOrders.Add(order);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(order);
    }

    public async Task<RestaurantOrderDto> AddItemToOrderAsync(Guid orderId, AddOrderItemRequest request, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.RestaurantOrders
            .Include(o => o.Items)
            .Include(o => o.Kots)
                .ThenInclude(k => k.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException($"Order with ID {orderId} was not found.");

        var menuItem = await _dbContext.MenuItems.FindAsync(new object[] { request.MenuItemId }, cancellationToken)
            ?? throw new NotFoundException($"Menu item with ID {request.MenuItemId} was not found.");

        var existingCount = order.Items.Count;
        var orderItem = order.AddItem(
            menuItem.Id,
            menuItem.Name,
            request.Quantity,
            menuItem.SellingPrice,
            menuItem.TaxRatePercent,
            menuItem.PreparationStation,
            request.SpecialInstructions
        );

        if (order.Items.Count > existingCount)
        {
            _dbContext.RestaurantOrderItems.Add(orderItem);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(order);
    }

    public async Task<RestaurantOrderDto> UpdateItemQuantityAsync(Guid orderId, Guid itemId, int quantity, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.RestaurantOrders
            .Include(o => o.Items)
            .Include(o => o.Kots)
                .ThenInclude(k => k.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException($"Order with ID {orderId} was not found.");

        order.UpdateItemQuantity(itemId, quantity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(order);
    }

    public async Task<RestaurantOrderDto> RemoveItemAsync(Guid orderId, Guid itemId, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.RestaurantOrders
            .Include(o => o.Items)
            .Include(o => o.Kots)
                .ThenInclude(k => k.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException($"Order with ID {orderId} was not found.");

        order.RemoveItem(itemId);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(order);
    }

    public async Task<List<KitchenOrderTicketDto>> FireKotAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.RestaurantOrders
            .Include(o => o.Items)
            .Include(o => o.Kots)
                .ThenInclude(k => k.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException($"Order with ID {orderId} was not found.");

        var kotCount = await _dbContext.KitchenOrderTickets.CountAsync(cancellationToken);
        var sequence = kotCount;

        var newKots = order.FireUnfiredItemsToKots(station =>
        {
            sequence++;
            return $"KOT-{sequence:D4}";
        });

        foreach (var kot in newKots)
        {
            _dbContext.KitchenOrderTickets.Add(kot);
            foreach (var item in kot.Items)
            {
                _dbContext.KotItems.Add(item);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return newKots.Select(MapKotToDto).ToList();
    }

    public async Task<List<KitchenOrderTicketDto>> GetKdsTicketsAsync(PreparationStation? station = null, KotStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.KitchenOrderTickets
            .Include(k => k.Items)
            .AsNoTracking();

        if (station.HasValue)
        {
            query = query.Where(k => k.Station == station.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(k => k.Status == status.Value);
        }
        else
        {
            // By default, live KDS shows tickets not yet served or cancelled
            query = query.Where(k => k.Status != KotStatus.Served && k.Status != KotStatus.Cancelled);
        }

        var tickets = await query.OrderBy(k => k.FiredAt).ToListAsync(cancellationToken);
        return tickets.Select(MapKotToDto).ToList();
    }

    public async Task<KitchenOrderTicketDto> UpdateKotStatusAsync(Guid kotId, KotStatus newStatus, CancellationToken cancellationToken = default)
    {
        var kot = await _dbContext.KitchenOrderTickets
            .Include(k => k.Items)
            .FirstOrDefaultAsync(k => k.Id == kotId, cancellationToken)
            ?? throw new NotFoundException($"Kitchen Order Ticket with ID {kotId} was not found.");

        switch (newStatus)
        {
            case KotStatus.InPreparation:
                kot.StartPreparation();
                break;
            case KotStatus.Ready:
                kot.MarkReady();
                break;
            case KotStatus.Served:
                kot.MarkServed();
                break;
            case KotStatus.Cancelled:
                kot.Cancel();
                break;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapKotToDto(kot);
    }

    public async Task<RestaurantOrderDto> SettleOrderAsync(Guid orderId, SettleOrderRequest request, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.RestaurantOrders
            .Include(o => o.Items)
            .Include(o => o.Kots)
                .ThenInclude(k => k.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException($"Order with ID {orderId} was not found.");

        order.RecalculateTotals(
            request.DiscountPercent,
            request.DiscountAmount,
            request.ServiceChargePercent,
            request.TipAmount
        );

        var salesInvoiceId = Guid.NewGuid();
        order.Settle(salesInvoiceId);

        if (order.TableId.HasValue)
        {
            var table = await _dbContext.DiningTables.FindAsync(new object[] { order.TableId.Value }, cancellationToken);
            if (table != null)
            {
                table.MarkNeedsCleaning();
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(order);
    }

    public async Task<SplitBillResultDto> SplitBillAsync(Guid orderId, SplitBillRequest request, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.RestaurantOrders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException($"Order with ID {orderId} was not found.");

        var shares = new List<SplitShareDto>();

        if (request.SplitType == SplitType.SplitEqually)
        {
            var count = request.SplitEvenGuestCount ?? (order.GuestCount > 0 ? order.GuestCount : 2);
            count = Math.Max(2, count);

            var subTotalPerPerson = Math.Round(order.SubTotal / count, 2);
            var taxPerPerson = Math.Round(order.TaxTotal / count, 2);
            var serviceChargePerPerson = Math.Round(order.ServiceChargeAmount / count, 2);
            var tipPerPerson = Math.Round(order.TipAmount / count, 2);
            var totalPerPerson = subTotalPerPerson + taxPerPerson + serviceChargePerPerson + tipPerPerson;

            for (int i = 1; i <= count; i++)
            {
                shares.Add(new SplitShareDto(
                    i,
                    subTotalPerPerson,
                    taxPerPerson,
                    serviceChargePerPerson,
                    tipPerPerson,
                    totalPerPerson,
                    new List<string> { $"Equal Share 1/{count} of Order {order.OrderNumber}" }
                ));
            }
        }
        else // SplitByItems
        {
            var splits = request.ItemSplits ?? new List<SplitItemSelection>();
            if (!splits.Any())
            {
                throw new InvalidOperationException("Item splits must be provided for SplitByItems.");
            }

            foreach (var split in splits)
            {
                var selectedItems = order.Items.Where(i => split.OrderItemIds.Contains(i.Id)).ToList();
                var subTotal = selectedItems.Sum(i => i.Quantity * i.UnitPrice);
                var tax = selectedItems.Sum(i => i.TaxAmount);

                // Pro-rate service charge and tip based on item subtotal ratio
                var ratio = order.SubTotal > 0 ? (subTotal / order.SubTotal) : 0;
                var serviceCharge = Math.Round(order.ServiceChargeAmount * ratio, 2);
                var tip = Math.Round(order.TipAmount * ratio, 2);
                var total = subTotal + tax + serviceCharge + tip;

                var itemSummaries = selectedItems.Select(i => $"{i.Quantity}x {i.ItemName} (${i.TotalPrice:F2})").ToList();

                shares.Add(new SplitShareDto(
                    split.SplitIndex,
                    subTotal,
                    tax,
                    serviceCharge,
                    tip,
                    total,
                    itemSummaries
                ));
            }
        }

        return new SplitBillResultDto(
            order.Id,
            order.OrderNumber,
            request.SplitType,
            shares
        );
    }

    private static RestaurantOrderDto MapToDto(RestaurantOrder order)
    {
        return new RestaurantOrderDto(
            order.Id,
            order.OrderNumber,
            order.OrderType,
            order.TableId,
            order.TableNumber,
            order.GuestCount,
            order.ServerUserId,
            order.ServerUserName,
            order.Status,
            order.PlacedAt,
            order.ClosedAt,
            order.SubTotal,
            order.TaxTotal,
            order.DiscountPercent,
            order.DiscountAmount,
            order.ServiceChargePercent,
            order.ServiceChargeAmount,
            order.TipAmount,
            order.GrandTotal,
            order.CustomerName,
            order.CustomerPhone,
            order.Notes,
            order.SalesInvoiceId,
            order.Items.Select(i => new RestaurantOrderItemDto(
                i.Id,
                i.OrderId,
                i.MenuItemId,
                i.ItemName,
                i.Quantity,
                i.UnitPrice,
                i.TaxRatePercent,
                i.TaxAmount,
                i.TotalPrice,
                i.SpecialInstructions,
                i.PreparationStation,
                i.IsFiredToKitchen,
                i.KotId
            )).ToList(),
            order.Kots.Select(MapKotToDto).ToList()
        );
    }

    private static KitchenOrderTicketDto MapKotToDto(KitchenOrderTicket kot)
    {
        return new KitchenOrderTicketDto(
            kot.Id,
            kot.KotNumber,
            kot.OrderId,
            kot.TableNumber,
            kot.Station,
            kot.Status,
            kot.FiredAt,
            kot.PreparationStartedAt,
            kot.ReadyAt,
            kot.ServedAt,
            kot.GetElapsedMinutes(DateTime.UtcNow),
            kot.Notes,
            kot.Items.Select(i => new KotItemDto(
                i.Id,
                i.KotId,
                i.MenuItemId,
                i.ItemName,
                i.Quantity,
                i.SpecialInstructions
            )).ToList()
        );
    }
}
