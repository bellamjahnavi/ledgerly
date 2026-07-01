using Ledgerly.Api.Common;
using Ledgerly.Api.DTOs.Categories;
using Ledgerly.Api.Models;
using Ledgerly.Api.Repositories.Interfaces;
using Ledgerly.Api.Services.Interfaces;

namespace Ledgerly.Api.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoryService(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<List<CategoryDto>> GetAllAsync(string userId)
    {
        var categories = await _categoryRepository.GetAllForUserAsync(userId);
        return categories.Select(ToDto).ToList();
    }

    public async Task<CategoryDto> CreateAsync(string userId, CreateCategoryDto dto)
    {
        var name = dto.Name.Trim();
        if (await _categoryRepository.ExistsByNameAsync(userId, name))
        {
            throw new ConflictException($"A category named '{name}' already exists.");
        }

        var category = new Category
        {
            Name = name,
            IsDefault = false,
            UserId = userId
        };

        await _categoryRepository.AddAsync(category);
        await _categoryRepository.SaveChangesAsync();

        return ToDto(category);
    }

    public async Task<CategoryDto> UpdateAsync(string userId, int id, UpdateCategoryDto dto)
    {
        var category = await _categoryRepository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException($"Category {id} was not found.");

        if (category.IsDefault)
        {
            throw new ConflictException("Default categories cannot be modified.");
        }

        var name = dto.Name.Trim();
        if (await _categoryRepository.ExistsByNameAsync(userId, name, excludeId: id))
        {
            throw new ConflictException($"A category named '{name}' already exists.");
        }

        category.Name = name;
        _categoryRepository.Update(category);
        await _categoryRepository.SaveChangesAsync();

        return ToDto(category);
    }

    public async Task DeleteAsync(string userId, int id)
    {
        var category = await _categoryRepository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException($"Category {id} was not found.");

        if (category.IsDefault)
        {
            throw new ConflictException("Default categories cannot be deleted.");
        }

        if (await _categoryRepository.IsInUseAsync(id))
        {
            throw new ConflictException("This category is used by existing transactions and cannot be deleted.");
        }

        _categoryRepository.Remove(category);
        await _categoryRepository.SaveChangesAsync();
    }

    private static CategoryDto ToDto(Category category) => new()
    {
        Id = category.Id,
        Name = category.Name,
        IsDefault = category.IsDefault
    };
}
