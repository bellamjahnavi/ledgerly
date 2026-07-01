using Ledgerly.Api.Data;
using Ledgerly.Api.Models;
using Ledgerly.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Ledgerly.Api.Repositories;

public class TransactionRepository : ITransactionRepository
{
    private readonly LedgerlyDbContext _context;

    public TransactionRepository(LedgerlyDbContext context)
    {
        _context = context;
    }

    public async Task<Transaction?> GetByIdAsync(int id, string userId)
    {
        return await _context.Transactions
            .Include(t => t.Category)
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
    }

    public async Task<List<Transaction>> GetAllForUserAsync(string userId)
    {
        return await _context.Transactions
            .Include(t => t.Category)
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.Date)
            .ThenBy(t => t.Id)
            .ToListAsync();
    }

    public async Task<(List<Transaction> Items, int TotalCount)> GetFilteredAsync(
        string userId,
        DateTime? startDate,
        DateTime? endDate,
        int? categoryId,
        TransactionType? type,
        int page,
        int pageSize)
    {
        var query = _context.Transactions
            .Include(t => t.Category)
            .Where(t => t.UserId == userId);

        if (startDate.HasValue)
        {
            query = query.Where(t => t.Date >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(t => t.Date <= endDate.Value);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(t => t.CategoryId == categoryId.Value);
        }

        if (type.HasValue)
        {
            query = query.Where(t => t.Type == type.Value);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task AddAsync(Transaction transaction)
    {
        await _context.Transactions.AddAsync(transaction);
    }

    public void Update(Transaction transaction)
    {
        _context.Transactions.Update(transaction);
    }

    public void Remove(Transaction transaction)
    {
        _context.Transactions.Remove(transaction);
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
