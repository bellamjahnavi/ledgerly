using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using Ledgerly.Api.Common;
using Ledgerly.Api.DTOs.Transactions;
using Ledgerly.Api.Models;
using Ledgerly.Api.Repositories.Interfaces;
using Ledgerly.Api.Services.Interfaces;

namespace Ledgerly.Api.Services;

public class ImportService : IImportService
{
    private const string MiscellaneousCategoryName = "Miscellaneous";
    private const string DateFormat = "d MMM yyyy";

    private readonly ITransactionRepository _transactionRepository;
    private readonly ICategoryRepository _categoryRepository;

    public ImportService(ITransactionRepository transactionRepository, ICategoryRepository categoryRepository)
    {
        _transactionRepository = transactionRepository;
        _categoryRepository = categoryRepository;
    }

    public async Task<ImportTransactionsResultDto> ImportTransactionsAsync(string userId, Stream csvStream, int year, string paymentMethod)
    {
        if (string.IsNullOrWhiteSpace(paymentMethod) || paymentMethod.Length > 50)
        {
            throw new ValidationAppException(nameof(paymentMethod), "Payment method is required and must be 50 characters or fewer.");
        }

        if (year < 1900 || year > 2100)
        {
            throw new ValidationAppException(nameof(year), "Year must be between 1900 and 2100.");
        }

        var categories = await _categoryRepository.GetAllForUserAsync(userId);
        var miscellaneous = categories.FirstOrDefault(c =>
            string.Equals(c.Name, MiscellaneousCategoryName, StringComparison.OrdinalIgnoreCase))
            ?? throw new NotFoundException($"The '{MiscellaneousCategoryName}' category was not found.");

        var result = new ImportTransactionsResultDto();
        var now = DateTime.UtcNow;

        using var reader = new StreamReader(csvStream);
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HeaderValidated = null,
            MissingFieldFound = null,
            TrimOptions = TrimOptions.Trim,
        };
        using var csv = new CsvReader(reader, config);

        await csv.ReadAsync();
        csv.ReadHeader();

        var rowNumber = 1;
        while (await csv.ReadAsync())
        {
            rowNumber++;

            var dateText = csv.GetField("Date") ?? string.Empty;
            var categoryText = (csv.GetField("Category") ?? string.Empty).Trim();
            var debitText = csv.GetField("Debit") ?? string.Empty;
            var creditText = csv.GetField("Credit") ?? string.Empty;
            var notes = (csv.GetField("Notes") ?? string.Empty).Trim();

            var rawSummary = $"{dateText} | {categoryText} | Debit={debitText} Credit={creditText}";

            if (string.IsNullOrWhiteSpace(dateText))
            {
                Skip(result, rowNumber, rawSummary, "Missing date (likely a subtotal/summary row).");
                continue;
            }

            if (!DateTime.TryParseExact($"{dateText} {year}", DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                Skip(result, rowNumber, rawSummary,
                    $"Could not parse date '{dateText}' for year {year} (e.g. Feb 29 is only valid in a leap year).");
                continue;
            }

            var hasDebit = decimal.TryParse(debitText, NumberStyles.Number, CultureInfo.InvariantCulture, out var debit) && debit > 0;
            var hasCredit = decimal.TryParse(creditText, NumberStyles.Number, CultureInfo.InvariantCulture, out var credit) && credit > 0;

            if (hasDebit && hasCredit)
            {
                Skip(result, rowNumber, rawSummary, "Both Debit and Credit are populated (ambiguous).");
                continue;
            }

            if (!hasDebit && !hasCredit)
            {
                Skip(result, rowNumber, rawSummary, "Both Debit and Credit are empty.");
                continue;
            }

            var description = string.IsNullOrWhiteSpace(notes) ? categoryText : $"{categoryText} — {notes}";
            if (description.Length > 500)
            {
                description = description[..500];
            }

            var transaction = new Transaction
            {
                UserId = userId,
                Date = date,
                Amount = hasDebit ? debit : credit,
                Type = hasDebit ? TransactionType.Expense : TransactionType.Income,
                Description = description,
                PaymentMethod = paymentMethod,
                CategoryId = miscellaneous.Id,
                CreatedAt = now,
                UpdatedAt = now
            };

            await _transactionRepository.AddAsync(transaction);

            result.ImportedCount++;
            if (hasDebit)
            {
                result.TotalDebits += debit;
            }
            else
            {
                result.TotalCredits += credit;
            }
        }

        await _transactionRepository.SaveChangesAsync();

        result.NetChange = result.TotalCredits - result.TotalDebits;
        return result;
    }

    private static void Skip(ImportTransactionsResultDto result, int rowNumber, string rawSummary, string reason)
    {
        result.SkippedCount++;
        result.SkippedRows.Add(new ImportSkippedRowDto
        {
            RowNumber = rowNumber,
            RawSummary = rawSummary,
            Reason = reason
        });
    }
}
