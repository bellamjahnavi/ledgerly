namespace Ledgerly.Api.Models;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsDefault { get; set; }

    // Null for the built-in seeded categories shared by all users; set for user-created categories.
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
