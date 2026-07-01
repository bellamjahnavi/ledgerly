using Ledgerly.Api.Data;
using Ledgerly.Api.Models;
using Ledgerly.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Ledgerly.Api.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly LedgerlyDbContext _context;

    public CategoryRepository(LedgerlyDbContext context)
    {
        _context = context;
    }

    public async Task<List<Category>> GetAllForUserAsync(string userId)
    {
        return await _context.Categories
            .Where(c => c.UserId == null || c.UserId == userId)
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<Category?> GetByIdAsync(int id, string userId)
    {
        return await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == id && (c.UserId == null || c.UserId == userId));
    }

    public async Task<bool> ExistsByNameAsync(string userId, string name, int? excludeId = null)
    {
        return await _context.Categories.AnyAsync(c =>
            (c.UserId == null || c.UserId == userId) &&
            c.Name.ToLower() == name.ToLower() &&
            (!excludeId.HasValue || c.Id != excludeId.Value));
    }

    public async Task<bool> IsInUseAsync(int categoryId)
    {
        return await _context.Transactions.AnyAsync(t => t.CategoryId == categoryId);
    }

    public async Task AddAsync(Category category)
    {
        await _context.Categories.AddAsync(category);
    }

    public void Update(Category category)
    {
        _context.Categories.Update(category);
    }

    public void Remove(Category category)
    {
        _context.Categories.Remove(category);
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
