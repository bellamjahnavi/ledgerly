namespace Ledgerly.Api.DTOs.Transactions;

public class ImportSkippedRowDto
{
    public int RowNumber { get; set; }
    public string RawSummary { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}
