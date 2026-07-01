using Ledgerly.Api.Models;

namespace Ledgerly.Api.Repositories.Interfaces;

public interface ITransactionRepository
{
    Task<Transaction?> GetByIdAsync(int id, string userId);
    Task<List<Transaction>> GetAllForUserAsync(string userId);
    Task<(List<Transaction> Items, int TotalCount)> GetFilteredAsync(
        string userId,
        DateTime? startDate,
        DateTime? endDate,
        int? categoryId,
        TransactionType? type,
        int page,
        int pageSize);
    Task AddAsync(Transaction transaction);
    void Update(Transaction transaction);
    void Remove(Transaction transaction);
    Task<bool> SaveChangesAsync();
}
