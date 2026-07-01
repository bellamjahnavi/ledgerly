using Ledgerly.Api.Models;

namespace Ledgerly.Api.Data;

public static class DefaultCategories
{
    public static readonly string[] Names =
    {
        "Rent",
        "Groceries",
        "Transit",
        "Mobile/Subscriptions",
        "Dining Out",
        "Shopping",
        "Loan/EMI Payments",
        "Tuition/Education",
        "Transfers to Others",
        "Salary",
        "Tax Refunds/Benefits",
        "Miscellaneous"
    };

    public static Category[] Seed()
    {
        return Names
            .Select((name, index) => new Category
            {
                Id = index + 1,
                Name = name,
                IsDefault = true,
                UserId = null
            })
            .ToArray();
    }
}
