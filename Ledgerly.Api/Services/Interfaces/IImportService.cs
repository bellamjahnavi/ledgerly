using Ledgerly.Api.DTOs.Transactions;

namespace Ledgerly.Api.Services.Interfaces;

public interface IImportService
{
    Task<ImportTransactionsResultDto> ImportTransactionsAsync(string userId, Stream csvStream, int year, string paymentMethod);
}
