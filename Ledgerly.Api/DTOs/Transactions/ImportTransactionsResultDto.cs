namespace Ledgerly.Api.DTOs.Transactions;

public class ImportTransactionsResultDto
{
    public int ImportedCount { get; set; }
    public int SkippedCount { get; set; }
    public List<ImportSkippedRowDto> SkippedRows { get; set; } = new();
    public decimal TotalDebits { get; set; }
    public decimal TotalCredits { get; set; }
    public decimal NetChange { get; set; }
}
