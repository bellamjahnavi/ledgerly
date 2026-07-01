using Ledgerly.Api.Models;

namespace Ledgerly.Api.DTOs.Transactions;

public class TransactionDto
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public string? Description { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;

    // Balance of all of the user's transactions up to and including this one, ordered by date then Id.
    public decimal RunningBalance { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
