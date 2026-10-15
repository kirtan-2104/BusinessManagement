using BusinessManagement.Modules.Restaurant.Entities;

namespace BusinessManagement.Modules.Restaurant.DTOs;

public record CreateRestaurantOrderRequest(
    OrderType OrderType,
    Guid? TableId = null,
    int GuestCount = 1,
    string? CustomerName = null,
    string? CustomerPhone = null,
    string? Notes = null
);

public record AddOrderItemRequest(
    Guid MenuItemId,
    int Quantity = 1,
    string? SpecialInstructions = null
);

public record UpdateOrderItemQuantityRequest(
    int Quantity
);

public record SettleOrderRequest(
    string PaymentMethod = "Cash",
    decimal? DiscountPercent = null,
    decimal? DiscountAmount = null,
    decimal? ServiceChargePercent = null,
    decimal? TipAmount = null,
    string? Notes = null
);

public record SplitItemSelection(
    int SplitIndex,
    List<Guid> OrderItemIds
);

public record SplitBillRequest(
    SplitType SplitType,
    int? SplitEvenGuestCount = null,
    List<SplitItemSelection>? ItemSplits = null
);

public record SplitShareDto(
    int ShareIndex,
    decimal SubTotal,
    decimal TaxAmount,
    decimal ServiceChargeAmount,
    decimal TipAmount,
    decimal TotalAmount,
    List<string> ItemSummaries
);

public record SplitBillResultDto(
    Guid OrderId,
    string OrderNumber,
    SplitType SplitType,
    List<SplitShareDto> Shares
);

public record KotItemDto(
    Guid Id,
    Guid KotId,
    Guid MenuItemId,
    string ItemName,
    int Quantity,
    string? SpecialInstructions
);

public record KitchenOrderTicketDto(
    Guid Id,
    string KotNumber,
    Guid OrderId,
    string TableNumber,
    PreparationStation Station,
    KotStatus Status,
    DateTime FiredAt,
    DateTime? PreparationStartedAt,
    DateTime? ReadyAt,
    DateTime? ServedAt,
    int ElapsedMinutes,
    string? Notes,
    List<KotItemDto> Items
);

public record RestaurantOrderItemDto(
    Guid Id,
    Guid OrderId,
    Guid MenuItemId,
    string ItemName,
    int Quantity,
    decimal UnitPrice,
    decimal TaxRatePercent,
    decimal TaxAmount,
    decimal TotalPrice,
    string? SpecialInstructions,
    PreparationStation PreparationStation,
    bool IsFiredToKitchen,
    Guid? KotId
);

public record RestaurantOrderDto(
    Guid Id,
    string OrderNumber,
    OrderType OrderType,
    Guid? TableId,
    string? TableNumber,
    int GuestCount,
    Guid ServerUserId,
    string ServerUserName,
    RestaurantOrderStatus Status,
    DateTime PlacedAt,
    DateTime? ClosedAt,
    decimal SubTotal,
    decimal TaxTotal,
    decimal DiscountPercent,
    decimal DiscountAmount,
    decimal ServiceChargePercent,
    decimal ServiceChargeAmount,
    decimal TipAmount,
    decimal GrandTotal,
    string? CustomerName,
    string? CustomerPhone,
    string? Notes,
    Guid? SalesInvoiceId,
    List<RestaurantOrderItemDto> Items,
    List<KitchenOrderTicketDto> Kots
);
