using DotnetMcpTemplate.Models.Responses;

namespace DotnetMcpTemplate.Services;

public interface IDashboardService
{
    Task<DashboardSummary> GetSummaryAsync(CancellationToken cancellationToken);
}
