using Microsoft.AspNetCore.Identity;

namespace Ledgerly.Api.Models;

public class ApplicationUser : IdentityUser
{
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    public ICollection<Category> Categories { get; set; } = new List<Category>();
}
