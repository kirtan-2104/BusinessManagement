using BusinessManagement.Api.Authorization;
using BusinessManagement.Finance.Core.DTOs;
using BusinessManagement.Finance.Core.Entities;
using BusinessManagement.Finance.Core.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/finance/accounts")]
public class AccountsController : ApiController
{
    private readonly IAccountService _accountService;

    public AccountsController(IAccountService accountService)
    {
        _accountService = accountService;
    }

    [HttpGet]
    [HasPermission("ACCOUNT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AccountDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AccountDto>>>> GetAccounts(
        [FromQuery] AccountClassification? classification,
        [FromQuery] bool activeOnly = false,
        CancellationToken ct = default)
    {
        var accounts = await _accountService.GetAccountsAsync(classification, activeOnly, ct);
        return OkResponse(accounts);
    }

    [HttpGet("tree")]
    [HasPermission("ACCOUNT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AccountTreeNodeDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AccountTreeNodeDto>>>> GetAccountTree(CancellationToken ct = default)
    {
        var tree = await _accountService.GetAccountTreeAsync(ct);
        return OkResponse(tree);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("ACCOUNT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<AccountDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<AccountDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<AccountDto>>> GetAccountById(Guid id, CancellationToken ct = default)
    {
        var account = await _accountService.GetAccountByIdAsync(id, ct);
        if (account == null)
            return FailResponse<AccountDto>("NOT_FOUND", $"Account '{id}' was not found.", StatusCodes.Status404NotFound);

        return OkResponse(account);
    }

    [HttpPost]
    [HasPermission("ACCOUNT_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<AccountDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<AccountDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<AccountDto>>> CreateAccount(
        [FromBody] CreateAccountDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var created = await _accountService.CreateAccountAsync(dto, ct);
            return CreatedResponse($"/api/v1/finance/accounts/{created.Id}", created);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return FailResponse<AccountDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPut("{id:guid}")]
    [HasPermission("ACCOUNT_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<AccountDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<AccountDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<AccountDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<AccountDto>>> UpdateAccount(
        Guid id,
        [FromBody] UpdateAccountDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var updated = await _accountService.UpdateAccountAsync(id, dto, ct);
            return OkResponse(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<AccountDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return FailResponse<AccountDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/deactivate")]
    [HasPermission("ACCOUNT_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<bool>>> DeactivateAccount(Guid id, CancellationToken ct = default)
    {
        try
        {
            var result = await _accountService.DeactivateAccountAsync(id, ct);
            return OkResponse(result);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<bool>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/activate")]
    [HasPermission("ACCOUNT_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<bool>>> ActivateAccount(Guid id, CancellationToken ct = default)
    {
        var result = await _accountService.ActivateAccountAsync(id, ct);
        return OkResponse(result);
    }

    [HttpPost("seed")]
    [HasPermission("ACCOUNT_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<bool>>> SeedAccounts(CancellationToken ct = default)
    {
        await _accountService.SeedStandardAccountsIfEmptyAsync(ct);
        return OkResponse(true);
    }
}
