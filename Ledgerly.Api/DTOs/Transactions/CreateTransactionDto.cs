using Ledgerly.Api.Models;

namespace Ledgerly.Api.DTOs.Transactions;

public class CreateTransactionDto
{
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public string? Description { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public int CategoryId { get; set; }
}
