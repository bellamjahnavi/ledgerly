using System.Text;
using Ledgerly.Api.Models;
using Ledgerly.Api.Repositories.Interfaces;
using Ledgerly.Api.Services;
using Moq;

namespace Ledgerly.Api.Tests.Unit.Services;

public class ImportServiceTests
{
    private const string UserId = "user-1";

    private readonly Mock<ITransactionRepository> _transactionRepo = new();
    private readonly Mock<ICategoryRepository> _categoryRepo = new();
    private readonly ImportService _sut;

    public ImportServiceTests()
    {
        var miscellaneous = new Category { Id = 12, Name = "Miscellaneous", IsDefault = true };
        _categoryRepo.Setup(r => r.GetAllForUserAsync(UserId)).ReturnsAsync(new List<Category> { miscellaneous });

        var added = new List<Transaction>();
        _transactionRepo.Setup(r => r.AddAsync(It.IsAny<Transaction>()))
            .Callback<Transaction>(added.Add)
            .Returns(Task.CompletedTask);
        _transactionRepo.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);
        Added = added;

        _sut = new ImportService(_transactionRepo.Object, _categoryRepo.Object);
    }

    private List<Transaction> Added { get; }

    private static Stream ToStream(string csv) => new MemoryStream(Encoding.UTF8.GetBytes(csv));

    [Fact]
    public async Task Import_DebitRow_ImportsAsExpenseWithCombinedDescription()
    {
        const string csv = "Date,Category,Debit,Credit,Notes\n7 Mar,Nishanth,9.77,,Bread and Cab money\n";

        var result = await _sut.ImportTransactionsAsync(UserId, ToStream(csv), 2024, "Cash");

        Assert.Equal(1, result.ImportedCount);
        Assert.Equal(0, result.SkippedCount);
        var transaction = Assert.Single(Added);
        Assert.Equal(TransactionType.Expense, transaction.Type);
        Assert.Equal(9.77m, transaction.Amount);
        Assert.Equal("Nishanth — Bread and Cab money", transaction.Description);
        Assert.Equal(12, transaction.CategoryId);
        Assert.Equal("Cash", transaction.PaymentMethod);
        Assert.Equal(new DateTime(2024, 3, 7), transaction.Date);
    }

    [Fact]
    public async Task Import_CreditRow_ImportsAsIncome()
    {
        const string csv = "Date,Category,Debit,Credit,Notes\n29 Feb,salary,,872.14,\n";

        var result = await _sut.ImportTransactionsAsync(UserId, ToStream(csv), 2024, "Bank Transfer");

        Assert.Equal(1, result.ImportedCount);
        var transaction = Assert.Single(Added);
        Assert.Equal(TransactionType.Income, transaction.Type);
        Assert.Equal(872.14m, transaction.Amount);
        Assert.Equal("salary", transaction.Description);
    }

    [Fact]
    public async Task Import_TotalRowWithBlankDate_IsSkipped()
    {
        const string csv = "Date,Category,Debit,Credit,Notes\n,Total,1088.09,2474.28,\n";

        var result = await _sut.ImportTransactionsAsync(UserId, ToStream(csv), 2024, "Cash");

        Assert.Equal(0, result.ImportedCount);
        Assert.Equal(1, result.SkippedCount);
        Assert.Empty(Added);
        Assert.Contains("date", result.SkippedRows[0].Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Import_Feb29InNonLeapYear_IsSkippedWithClearReason()
    {
        const string csv = "Date,Category,Debit,Credit,Notes\n29 Feb,salary,,872.14,\n";

        var result = await _sut.ImportTransactionsAsync(UserId, ToStream(csv), 2025, "Cash");

        Assert.Equal(0, result.ImportedCount);
        Assert.Equal(1, result.SkippedCount);
        Assert.Contains("29 Feb", result.SkippedRows[0].Reason);
    }

    [Fact]
    public async Task Import_Feb29InLeapYear_Succeeds()
    {
        const string csv = "Date,Category,Debit,Credit,Notes\n29 Feb,salary,,872.14,\n";

        var result = await _sut.ImportTransactionsAsync(UserId, ToStream(csv), 2024, "Cash");

        Assert.Equal(1, result.ImportedCount);
        Assert.Equal(new DateTime(2024, 2, 29), Added[0].Date);
    }

    [Fact]
    public async Task Import_BothDebitAndCreditBlank_IsSkipped()
    {
        const string csv = "Date,Category,Debit,Credit,Notes\n5 Mar,GIC,,,\n";

        var result = await _sut.ImportTransactionsAsync(UserId, ToStream(csv), 2024, "Cash");

        Assert.Equal(0, result.ImportedCount);
        Assert.Equal(1, result.SkippedCount);
        Assert.Contains("empty", result.SkippedRows[0].Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Import_TotalsAndNetChange_AreComputedAcrossRows()
    {
        const string csv = "Date,Category,Debit,Credit,Notes\n" +
                            "2 Mar,rent,850,,\n" +
                            "15 Mar,salary,,872.14,\n";

        var result = await _sut.ImportTransactionsAsync(UserId, ToStream(csv), 2024, "Cash");

        Assert.Equal(2, result.ImportedCount);
        Assert.Equal(850m, result.TotalDebits);
        Assert.Equal(872.14m, result.TotalCredits);
        Assert.Equal(872.14m - 850m, result.NetChange);
    }
}
