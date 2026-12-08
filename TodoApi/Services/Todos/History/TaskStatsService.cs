using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models.Todos.History;

namespace TodoApi.Services.Todos.History;

public sealed class TaskStatsService(TodoDb db) : ITaskStatsService
{
    public async Task<List<TaskMonthlyStatsDTO>> GetYearlyStatsAsync(
        int userId,
        int year,
        int? todoGroupId,
        CancellationToken cancellationToken)
    {
        var accessibleGroupIds = db.TodoGroupMembers
            .Where(member => member.UserId == userId)
            .Select(member => member.TodoGroupId);

        var aggregates = db.TaskStatsMonthly
            .Where(stats =>
                stats.Year == year &&
                (stats.UserId == userId ||
                 (stats.TodoGroupIdSnapshot != null &&
                  accessibleGroupIds.Contains(stats.TodoGroupIdSnapshot.Value))))
            .Where(stats => todoGroupId == null || stats.TodoGroupIdSnapshot == todoGroupId)
            .Select(stats => new TaskMonthlyStatsDTO(
                stats.Year,
                stats.Month,
                stats.TaskDefinitionKey,
                stats.TaskNameSnapshot,
                stats.TodoGroupIdSnapshot,
                stats.TodoGroupNameSnapshot,
                stats.Type,
                stats.EventCount,
                stats.TotalDaysLate));

        var recentEvents = db.TaskOutcomeEvents
            .Where(e =>
                !e.IsAggregated && e.EventDate.Year == year &&
                (e.UserId == userId ||
                 (e.TodoGroupIdSnapshot != null &&
                  accessibleGroupIds.Contains(e.TodoGroupIdSnapshot.Value))))
            .Where(e => todoGroupId == null || e.TodoGroupIdSnapshot == todoGroupId)
            .Select(e => new TaskMonthlyStatsDTO(
                e.EventDate.Year,
                e.EventDate.Month,
                e.TaskDefinitionKey,
                e.TaskNameSnapshot,
                e.TodoGroupIdSnapshot,
                e.TodoGroupNameSnapshot,
                e.Type,
                1,
                e.DaysLate ?? 0));

        return await aggregates
            .Concat(recentEvents)
            .GroupBy(item => new
            {
                item.Year,
                item.Month,
                item.TaskDefinitionKey,
                item.TaskName,
                item.TodoGroupId,
                item.TodoGroupName,
                item.Outcome
            })
            .Select(group => new TaskMonthlyStatsDTO(
                group.Key.Year,
                group.Key.Month,
                group.Key.TaskDefinitionKey,
                group.Key.TaskName,
                group.Key.TodoGroupId,
                group.Key.TodoGroupName == string.Empty ? null : group.Key.TodoGroupName,
                group.Key.Outcome,
                group.Sum(item => item.Count),
                group.Sum(item => item.TotalDaysLate)))
            .OrderBy(item => item.Month)
            .ThenBy(item => item.TodoGroupName)
            .ThenBy(item => item.TaskName)
            .ToListAsync(cancellationToken);
    }
}
