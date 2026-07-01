using Ledgerly.Api.Models;

namespace Ledgerly.Api.Repositories.Interfaces;

public interface ICategoryRepository
{
    Task<List<Category>> GetAllForUserAsync(string userId);
    Task<Category?> GetByIdAsync(int id, string userId);
    Task<bool> ExistsByNameAsync(string userId, string name, int? excludeId = null);
    Task<bool> IsInUseAsync(int categoryId);
    Task AddAsync(Category category);
    void Update(Category category);
    void Remove(Category category);
    Task<bool> SaveChangesAsync();
}
