using Ledgerly.Api.DTOs.Dashboard;
using Ledgerly.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ledgerly.Api.Controllers;

[Authorize]
[Route("api/dashboard")]
public class DashboardController : ApiControllerBase
{
    private readonly ITransactionService _transactionService;

    public DashboardController(ITransactionService transactionService)
    {
        _transactionService = transactionService;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary([FromQuery] int? year, [FromQuery] int? month)
    {
        return Ok(await _transactionService.GetDashboardSummaryAsync(CurrentUserId, year, month));
    }
}
