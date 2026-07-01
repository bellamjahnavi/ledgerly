using Ledgerly.Api.DTOs.Categories;

namespace Ledgerly.Api.Services.Interfaces;

public interface ICategoryService
{
    Task<List<CategoryDto>> GetAllAsync(string userId);
    Task<CategoryDto> CreateAsync(string userId, CreateCategoryDto dto);
    Task<CategoryDto> UpdateAsync(string userId, int id, UpdateCategoryDto dto);
    Task DeleteAsync(string userId, int id);
}
