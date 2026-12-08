using TodoApi.DTOs;

namespace TodoApi.Services.Todos.History;

public interface ITaskStatsService
{
    Task<List<TaskMonthlyStatsDTO>> GetYearlyStatsAsync(
        int userId,
        int year,
        int? todoGroupId,
        CancellationToken cancellationToken);
}
