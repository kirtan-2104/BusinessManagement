using BusinessManagement.Modules.Manufacturing.DTOs;
using BusinessManagement.Modules.Manufacturing.Entities;
using BusinessManagement.Modules.Manufacturing.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
public class ManufacturingController : ApiController
{
    private readonly IBomService _bomService;
    private readonly IProductionOrderService _orderService;

    public ManufacturingController(
        IBomService bomService,
        IProductionOrderService orderService)
    {
        _bomService = bomService;
        _orderService = orderService;
    }

    [HttpGet("boms")]
    public async Task<ActionResult<ApiResponse<List<BomDto>>>> GetBoms([FromQuery] Guid? finishedGoodProductId, CancellationToken ct)
    {
        var boms = await _bomService.GetBomsAsync(finishedGoodProductId, ct);
        return OkResponse(boms);
    }

    [HttpGet("boms/{id}")]
    public async Task<ActionResult<ApiResponse<BomDto?>>> GetBom(Guid id, CancellationToken ct)
    {
        var bom = await _bomService.GetBomByIdAsync(id, ct);
        return OkResponse(bom);
    }

    [HttpPost("boms")]
    public async Task<ActionResult<ApiResponse<BomDto>>> CreateBom([FromBody] CreateBomRequest request, CancellationToken ct)
    {
        var bom = await _bomService.CreateBomAsync(request, ct);
        return CreatedResponse($"/api/v1/manufacturing/boms/{bom.Id}", bom);
    }

    [HttpPost("boms/{id}/activate")]
    public async Task<ActionResult<ApiResponse<BomDto>>> ActivateBom(Guid id, CancellationToken ct)
    {
        var bom = await _bomService.ActivateBomAsync(id, ct);
        return OkResponse(bom);
    }

    [HttpPost("boms/{id}/deprecate")]
    public async Task<ActionResult<ApiResponse<BomDto>>> DeprecateBom(Guid id, CancellationToken ct)
    {
        var bom = await _bomService.DeprecateBomAsync(id, ct);
        return OkResponse(bom);
    }

    [HttpGet("orders")]
    public async Task<ActionResult<ApiResponse<List<ProductionOrderDto>>>> GetOrders([FromQuery] ProductionOrderStatus? status, CancellationToken ct)
    {
        var orders = await _orderService.GetOrdersAsync(status, ct);
        return OkResponse(orders);
    }

    [HttpGet("orders/{id}")]
    public async Task<ActionResult<ApiResponse<ProductionOrderDto?>>> GetOrder(Guid id, CancellationToken ct)
    {
        var order = await _orderService.GetOrderByIdAsync(id, ct);
        return OkResponse(order);
    }

    [HttpPost("orders")]
    public async Task<ActionResult<ApiResponse<ProductionOrderDto>>> CreateOrder([FromBody] CreateProductionOrderRequest request, CancellationToken ct)
    {
        var order = await _orderService.CreateOrderAsync(request, ct);
        return CreatedResponse($"/api/v1/manufacturing/orders/{order.Id}", order);
    }

    [HttpPost("orders/{id}/release")]
    public async Task<ActionResult<ApiResponse<ProductionOrderDto>>> ReleaseOrder(Guid id, CancellationToken ct)
    {
        var order = await _orderService.ReleaseOrderAsync(id, ct);
        return OkResponse(order);
    }

    [HttpPost("orders/{id}/issue-materials")]
    public async Task<ActionResult<ApiResponse<ProductionIssueDto>>> IssueMaterials(Guid id, [FromBody] IssueMaterialsRequest request, CancellationToken ct)
    {
        var issue = await _orderService.IssueMaterialsAsync(id, request, ct);
        return OkResponse(issue);
    }

    [HttpPost("orders/{id}/complete")]
    public async Task<ActionResult<ApiResponse<ProductionReceiptDto>>> CompleteOrder(Guid id, [FromBody] CompleteProductionRequest request, CancellationToken ct)
    {
        var receipt = await _orderService.CompleteOrderAsync(id, request, ct);
        return OkResponse(receipt);
    }

    [HttpGet("orders/{id}/cost-sheet")]
    public async Task<ActionResult<ApiResponse<ProductionCostSheetDto>>> GetCostSheet(Guid id, CancellationToken ct)
    {
        var costSheet = await _orderService.GetCostSheetAsync(id, ct);
        return OkResponse(costSheet);
    }
}
