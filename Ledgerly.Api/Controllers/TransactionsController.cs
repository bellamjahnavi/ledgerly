using FluentValidation;
using Ledgerly.Api.Common;
using Ledgerly.Api.DTOs.Transactions;
using Ledgerly.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ledgerly.Api.Controllers;

[Authorize]
[Route("api/transactions")]
public class TransactionsController : ApiControllerBase
{
    private readonly ITransactionService _transactionService;
    private readonly IImportService _importService;
    private readonly IValidator<CreateTransactionDto> _createValidator;
    private readonly IValidator<UpdateTransactionDto> _updateValidator;

    public TransactionsController(
        ITransactionService transactionService,
        IImportService importService,
        IValidator<CreateTransactionDto> createValidator,
        IValidator<UpdateTransactionDto> updateValidator)
    {
        _transactionService = transactionService;
        _importService = importService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    public async Task<ActionResult<DTOs.PagedResultDto<TransactionDto>>> GetAll([FromQuery] TransactionQueryDto query)
    {
        return Ok(await _transactionService.GetPagedAsync(CurrentUserId, query));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TransactionDto>> GetById(int id)
    {
        return Ok(await _transactionService.GetByIdAsync(CurrentUserId, id));
    }

    [HttpPost]
    public async Task<ActionResult<TransactionDto>> Create(CreateTransactionDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var result = await _transactionService.CreateAsync(CurrentUserId, dto);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TransactionDto>> Update(int id, UpdateTransactionDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);
        var result = await _transactionService.UpdateAsync(CurrentUserId, id, dto);
        return Ok(result);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _transactionService.DeleteAsync(CurrentUserId, id);
        return NoContent();
    }

    [HttpPost("import")]
    public async Task<ActionResult<ImportTransactionsResultDto>> Import(IFormFile file, [FromForm] int year, [FromForm] string paymentMethod)
    {
        if (file is null || file.Length == 0)
        {
            throw new ValidationAppException(nameof(file), "A CSV file is required.");
        }

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException(nameof(file), "Only .csv files are supported.");
        }

        await using var stream = file.OpenReadStream();
        var result = await _importService.ImportTransactionsAsync(CurrentUserId, stream, year, paymentMethod);
        return Ok(result);
    }
}
