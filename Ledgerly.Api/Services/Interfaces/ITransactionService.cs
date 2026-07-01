using Ledgerly.Api.DTOs;
using Ledgerly.Api.DTOs.Dashboard;
using Ledgerly.Api.DTOs.Transactions;

namespace Ledgerly.Api.Services.Interfaces;

public interface ITransactionService
{
    Task<PagedResultDto<TransactionDto>> GetPagedAsync(string userId, TransactionQueryDto query);
    Task<TransactionDto> GetByIdAsync(string userId, int id);
    Task<TransactionDto> CreateAsync(string userId, CreateTransactionDto dto);
    Task<TransactionDto> UpdateAsync(string userId, int id, UpdateTransactionDto dto);
    Task DeleteAsync(string userId, int id);
    Task<DashboardSummaryDto> GetDashboardSummaryAsync(string userId, int? year, int? month);
}
