namespace Ledgerly.Api.DTOs.Dashboard;

public class DashboardSummaryDto
{
    public decimal RunningBalance { get; set; }
    public decimal MonthlyIncome { get; set; }
    public decimal MonthlyExpense { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public List<CategoryBreakdownItemDto> CategoryBreakdown { get; set; } = new();
}
