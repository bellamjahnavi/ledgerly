using Ledgerly.Api.Common;
using Ledgerly.Api.DTOs.Categories;
using Ledgerly.Api.Models;
using Ledgerly.Api.Repositories.Interfaces;
using Ledgerly.Api.Services;
using Moq;

namespace Ledgerly.Api.Tests.Unit.Services;

public class CategoryServiceTests
{
    private const string UserId = "user-1";

    private readonly Mock<ICategoryRepository> _categoryRepo = new();
    private readonly CategoryService _sut;

    public CategoryServiceTests()
    {
        _sut = new CategoryService(_categoryRepo.Object);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsDefaultsAndUserCategoriesMapped()
    {
        var categories = new List<Category>
        {
            new() { Id = 1, Name = "Rent", IsDefault = true, UserId = null },
            new() { Id = 20, Name = "Side Hustle", IsDefault = false, UserId = UserId }
        };
        _categoryRepo.Setup(r => r.GetAllForUserAsync(UserId)).ReturnsAsync(categories);

        var result = await _sut.GetAllAsync(UserId);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, c => c.Name == "Rent" && c.IsDefault);
        Assert.Contains(result, c => c.Name == "Side Hustle" && !c.IsDefault);
    }

    [Fact]
    public async Task CreateAsync_DuplicateName_ThrowsConflictException()
    {
        _categoryRepo.Setup(r => r.ExistsByNameAsync(UserId, "Groceries", null)).ReturnsAsync(true);

        var dto = new CreateCategoryDto { Name = "Groceries" };

        await Assert.ThrowsAsync<ConflictException>(() => _sut.CreateAsync(UserId, dto));
        _categoryRepo.Verify(r => r.AddAsync(It.IsAny<Category>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_UniqueName_AddsCategoryOwnedByUser()
    {
        _categoryRepo.Setup(r => r.ExistsByNameAsync(UserId, "Side Hustle", null)).ReturnsAsync(false);

        Category? added = null;
        _categoryRepo.Setup(r => r.AddAsync(It.IsAny<Category>()))
            .Callback<Category>(c => added = c)
            .Returns(Task.CompletedTask);

        var dto = new CreateCategoryDto { Name = "Side Hustle" };
        var result = await _sut.CreateAsync(UserId, dto);

        Assert.NotNull(added);
        Assert.Equal(UserId, added!.UserId);
        Assert.False(added.IsDefault);
        Assert.Equal("Side Hustle", result.Name);
        _categoryRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_DefaultCategory_ThrowsConflictException()
    {
        var defaultCategory = new Category { Id = 1, Name = "Rent", IsDefault = true, UserId = null };
        _categoryRepo.Setup(r => r.GetByIdAsync(1, UserId)).ReturnsAsync(defaultCategory);

        var dto = new UpdateCategoryDto { Name = "New Name" };

        await Assert.ThrowsAsync<ConflictException>(() => _sut.UpdateAsync(UserId, 1, dto));
    }

    [Fact]
    public async Task DeleteAsync_MissingCategory_ThrowsNotFoundException()
    {
        _categoryRepo.Setup(r => r.GetByIdAsync(5, UserId)).ReturnsAsync((Category?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.DeleteAsync(UserId, 5));
    }

    [Fact]
    public async Task DeleteAsync_CategoryInUse_ThrowsConflictException()
    {
        var category = new Category { Id = 20, Name = "Side Hustle", IsDefault = false, UserId = UserId };
        _categoryRepo.Setup(r => r.GetByIdAsync(20, UserId)).ReturnsAsync(category);
        _categoryRepo.Setup(r => r.IsInUseAsync(20)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.DeleteAsync(UserId, 20));
        _categoryRepo.Verify(r => r.Remove(It.IsAny<Category>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_UnusedUserCategory_RemovesAndSaves()
    {
        var category = new Category { Id = 20, Name = "Side Hustle", IsDefault = false, UserId = UserId };
        _categoryRepo.Setup(r => r.GetByIdAsync(20, UserId)).ReturnsAsync(category);
        _categoryRepo.Setup(r => r.IsInUseAsync(20)).ReturnsAsync(false);

        await _sut.DeleteAsync(UserId, 20);

        _categoryRepo.Verify(r => r.Remove(category), Times.Once);
        _categoryRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }
}
