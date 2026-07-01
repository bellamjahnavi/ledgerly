using Ledgerly.Api.Common;
using Ledgerly.Api.DTOs.Transactions;
using Ledgerly.Api.Models;
using Ledgerly.Api.Repositories.Interfaces;
using Ledgerly.Api.Services;
using Moq;

namespace Ledgerly.Api.Tests.Unit.Services;

public class TransactionServiceTests
{
    private const string UserId = "user-1";

    private readonly Mock<ITransactionRepository> _transactionRepo = new();
    private readonly Mock<ICategoryRepository> _categoryRepo = new();
    private readonly TransactionService _sut;

    public TransactionServiceTests()
    {
        _sut = new TransactionService(_transactionRepo.Object, _categoryRepo.Object);
    }

    private static Category MakeCategory(int id, string name) => new() { Id = id, Name = name, IsDefault = true };

    private static Transaction MakeTransaction(int id, DateTime date, decimal amount, TransactionType type, Category category)
        => new()
        {
            Id = id,
            Date = date,
            Amount = amount,
            Type = type,
            PaymentMethod = "Cash",
            CategoryId = category.Id,
            Category = category,
            UserId = UserId,
            CreatedAt = date,
            UpdatedAt = date
        };

    [Fact]
    public async Task GetPagedAsync_RunningBalance_ReflectsFullHistoryNotJustFilteredPage()
    {
        var salary = MakeCategory(1, "Salary");
        var groceries = MakeCategory(2, "Groceries");

        var t1 = MakeTransaction(1, new DateTime(2026, 1, 1), 1000m, TransactionType.Income, salary);
        var t2 = MakeTransaction(2, new DateTime(2026, 1, 15), 200m, TransactionType.Expense, groceries);
        var t3 = MakeTransaction(3, new DateTime(2026, 2, 1), 500m, TransactionType.Income, salary);

        _transactionRepo.Setup(r => r.GetAllForUserAsync(UserId))
            .ReturnsAsync(new List<Transaction> { t1, t2, t3 });

        // Simulate filtering down to only the Groceries category - a single, unrelated transaction.
        _transactionRepo.Setup(r => r.GetFilteredAsync(UserId, null, null, groceries.Id, null, 1, 20))
            .ReturnsAsync((new List<Transaction> { t2 }, 1));

        var query = new TransactionQueryDto { CategoryId = groceries.Id, Page = 1, PageSize = 20 };

        var result = await _sut.GetPagedAsync(UserId, query);

        var item = Assert.Single(result.Items);
        // Balance after t1 (+1000) and t2 (-200) = 800, even though t3 (a later, unrelated Salary
        // transaction) is excluded from this filtered page.
        Assert.Equal(800m, item.RunningBalance);
    }

    [Fact]
    public async Task CreateAsync_UnknownCategory_ThrowsValidationAppException()
    {
        _categoryRepo.Setup(r => r.GetByIdAsync(99, UserId)).ReturnsAsync((Category?)null);

        var dto = new CreateTransactionDto
        {
            Date = DateTime.UtcNow,
            Amount = 50m,
            Type = TransactionType.Expense,
            PaymentMethod = "Cash",
            CategoryId = 99
        };

        await Assert.ThrowsAsync<ValidationAppException>(() => _sut.CreateAsync(UserId, dto));

        _transactionRepo.Verify(r => r.AddAsync(It.IsAny<Transaction>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ValidCategory_PersistsAndReturnsMappedDto()
    {
        var salary = MakeCategory(1, "Salary");
        _categoryRepo.Setup(r => r.GetByIdAsync(salary.Id, UserId)).ReturnsAsync(salary);

        Transaction? saved = null;
        _transactionRepo.Setup(r => r.AddAsync(It.IsAny<Transaction>()))
            .Callback<Transaction>(t =>
            {
                t.Id = 42;
                t.Category = salary;
                saved = t;
            })
            .Returns(Task.CompletedTask);
        _transactionRepo.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);
        _transactionRepo.Setup(r => r.GetByIdAsync(42, UserId)).ReturnsAsync(() => saved);
        _transactionRepo.Setup(r => r.GetAllForUserAsync(UserId)).ReturnsAsync(() => new List<Transaction> { saved! });

        var dto = new CreateTransactionDto
        {
            Date = new DateTime(2026, 3, 1),
            Amount = 1200m,
            Type = TransactionType.Income,
            Description = "Paycheck",
            PaymentMethod = "Bank Transfer",
            CategoryId = salary.Id
        };

        var result = await _sut.CreateAsync(UserId, dto);

        Assert.Equal(42, result.Id);
        Assert.Equal("Salary", result.CategoryName);
        Assert.Equal(1200m, result.RunningBalance);
        _transactionRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_MissingTransaction_ThrowsNotFoundException()
    {
        _transactionRepo.Setup(r => r.GetByIdAsync(1, UserId)).ReturnsAsync((Transaction?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(UserId, 1));
    }

    [Fact]
    public async Task DeleteAsync_ExistingTransaction_RemovesAndSaves()
    {
        var category = MakeCategory(1, "Misc");
        var transaction = MakeTransaction(5, DateTime.UtcNow, 10m, TransactionType.Expense, category);
        _transactionRepo.Setup(r => r.GetByIdAsync(5, UserId)).ReturnsAsync(transaction);

        await _sut.DeleteAsync(UserId, 5);

        _transactionRepo.Verify(r => r.Remove(transaction), Times.Once);
        _transactionRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetDashboardSummaryAsync_ComputesRunningBalanceMonthlyTotalsAndBreakdown()
    {
        var salary = MakeCategory(1, "Salary");
        var groceries = MakeCategory(2, "Groceries");

        var januaryIncome = MakeTransaction(1, new DateTime(2026, 1, 10), 1000m, TransactionType.Income, salary);
        var februaryIncome = MakeTransaction(2, new DateTime(2026, 2, 5), 500m, TransactionType.Income, salary);
        var februaryExpense = MakeTransaction(3, new DateTime(2026, 2, 10), 150m, TransactionType.Expense, groceries);

        _transactionRepo.Setup(r => r.GetAllForUserAsync(UserId))
            .ReturnsAsync(new List<Transaction> { januaryIncome, februaryIncome, februaryExpense });

        var summary = await _sut.GetDashboardSummaryAsync(UserId, 2026, 2);

        Assert.Equal(1350m, summary.RunningBalance); // 1000 + 500 - 150 across all history
        Assert.Equal(500m, summary.MonthlyIncome);   // February only
        Assert.Equal(150m, summary.MonthlyExpense);  // February only
        Assert.Equal(2, summary.CategoryBreakdown.Count);
        Assert.Contains(summary.CategoryBreakdown, b => b.CategoryName == "Salary" && b.Total == 500m);
        Assert.Contains(summary.CategoryBreakdown, b => b.CategoryName == "Groceries" && b.Total == 150m);
    }
}
