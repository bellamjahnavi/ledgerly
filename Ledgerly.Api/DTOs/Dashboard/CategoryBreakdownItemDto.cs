using Ledgerly.Api.Models;

namespace Ledgerly.Api.DTOs.Dashboard;

public class CategoryBreakdownItemDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public TransactionType Type { get; set; }
    public decimal Total { get; set; }
}
