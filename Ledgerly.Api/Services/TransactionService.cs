using Ledgerly.Api.Common;
using Ledgerly.Api.DTOs;
using Ledgerly.Api.DTOs.Dashboard;
using Ledgerly.Api.DTOs.Transactions;
using Ledgerly.Api.Models;
using Ledgerly.Api.Repositories.Interfaces;
using Ledgerly.Api.Services.Interfaces;

namespace Ledgerly.Api.Services;

public class TransactionService : ITransactionService
{
    private readonly ITransactionRepository _transactionRepository;
    private readonly ICategoryRepository _categoryRepository;

    public TransactionService(ITransactionRepository transactionRepository, ICategoryRepository categoryRepository)
    {
        _transactionRepository = transactionRepository;
        _categoryRepository = categoryRepository;
    }

    public async Task<PagedResultDto<TransactionDto>> GetPagedAsync(string userId, TransactionQueryDto query)
    {
        var allForUser = await _transactionRepository.GetAllForUserAsync(userId);
        var runningBalances = ComputeRunningBalances(allForUser);

        var (items, totalCount) = await _transactionRepository.GetFilteredAsync(
            userId, query.StartDate, query.EndDate, query.CategoryId, query.Type, query.Page, query.PageSize);

        var dtos = items.Select(t => ToDto(t, runningBalances[t.Id])).ToList();

        return new PagedResultDto<TransactionDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }

    public async Task<TransactionDto> GetByIdAsync(string userId, int id)
    {
        var transaction = await _transactionRepository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException($"Transaction {id} was not found.");

        var allForUser = await _transactionRepository.GetAllForUserAsync(userId);
        var runningBalances = ComputeRunningBalances(allForUser);

        return ToDto(transaction, runningBalances[transaction.Id]);
    }

    public async Task<TransactionDto> CreateAsync(string userId, CreateTransactionDto dto)
    {
        await EnsureCategoryAccessibleAsync(userId, dto.CategoryId);

        var now = DateTime.UtcNow;
        var transaction = new Transaction
        {
            UserId = userId,
            Date = dto.Date,
            Amount = dto.Amount,
            Type = dto.Type,
            Description = dto.Description,
            PaymentMethod = dto.PaymentMethod,
            CategoryId = dto.CategoryId,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _transactionRepository.AddAsync(transaction);
        await _transactionRepository.SaveChangesAsync();

        return await GetByIdAsync(userId, transaction.Id);
    }

    public async Task<TransactionDto> UpdateAsync(string userId, int id, UpdateTransactionDto dto)
    {
        var transaction = await _transactionRepository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException($"Transaction {id} was not found.");

        await EnsureCategoryAccessibleAsync(userId, dto.CategoryId);

        transaction.Date = dto.Date;
        transaction.Amount = dto.Amount;
        transaction.Type = dto.Type;
        transaction.Description = dto.Description;
        transaction.PaymentMethod = dto.PaymentMethod;
        transaction.CategoryId = dto.CategoryId;
        transaction.UpdatedAt = DateTime.UtcNow;

        _transactionRepository.Update(transaction);
        await _transactionRepository.SaveChangesAsync();

        return await GetByIdAsync(userId, transaction.Id);
    }

    public async Task DeleteAsync(string userId, int id)
    {
        var transaction = await _transactionRepository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException($"Transaction {id} was not found.");

        _transactionRepository.Remove(transaction);
        await _transactionRepository.SaveChangesAsync();
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(string userId, int? year, int? month)
    {
        var now = DateTime.UtcNow;
        var targetYear = year ?? now.Year;
        var targetMonth = month ?? now.Month;

        var allForUser = await _transactionRepository.GetAllForUserAsync(userId);
        var runningBalance = allForUser.Sum(Signed);

        var monthTransactions = allForUser
            .Where(t => t.Date.Year == targetYear && t.Date.Month == targetMonth)
            .ToList();

        var monthlyIncome = monthTransactions.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
        var monthlyExpense = monthTransactions.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);

        var breakdown = monthTransactions
            .GroupBy(t => new { t.CategoryId, t.Category!.Name, t.Type })
            .Select(g => new CategoryBreakdownItemDto
            {
                CategoryId = g.Key.CategoryId,
                CategoryName = g.Key.Name,
                Type = g.Key.Type,
                Total = g.Sum(t => t.Amount)
            })
            .OrderByDescending(b => b.Total)
            .ToList();

        return new DashboardSummaryDto
        {
            RunningBalance = runningBalance,
            MonthlyIncome = monthlyIncome,
            MonthlyExpense = monthlyExpense,
            Year = targetYear,
            Month = targetMonth,
            CategoryBreakdown = breakdown
        };
    }

    private async Task EnsureCategoryAccessibleAsync(string userId, int categoryId)
    {
        var category = await _categoryRepository.GetByIdAsync(categoryId, userId);
        if (category is null)
        {
            throw new ValidationAppException(nameof(CreateTransactionDto.CategoryId), "The specified category does not exist.");
        }
    }

    private static decimal Signed(Transaction t) => t.Type == TransactionType.Income ? t.Amount : -t.Amount;

    private static Dictionary<int, decimal> ComputeRunningBalances(List<Transaction> transactionsOrderedByDateAsc)
    {
        var balances = new Dictionary<int, decimal>();
        decimal running = 0;
        foreach (var t in transactionsOrderedByDateAsc)
        {
            running += Signed(t);
            balances[t.Id] = running;
        }

        return balances;
    }

    private static TransactionDto ToDto(Transaction t, decimal runningBalance) => new()
    {
        Id = t.Id,
        Date = t.Date,
        Amount = t.Amount,
        Type = t.Type,
        Description = t.Description,
        PaymentMethod = t.PaymentMethod,
        CategoryId = t.CategoryId,
        CategoryName = t.Category?.Name ?? string.Empty,
        RunningBalance = runningBalance,
        CreatedAt = t.CreatedAt,
        UpdatedAt = t.UpdatedAt
    };
}
