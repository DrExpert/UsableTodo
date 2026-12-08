using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.Models.Todos.History;

namespace TodoApi.Services.Todos.History;

public sealed class TaskOutcomeCompactionService(
    TodoDb db,
    IConfiguration configuration) : ITaskOutcomeCompactionService
{
    public async Task CompactExpiredEventsAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var retentionDays = int.TryParse(configuration["Statistics:DetailRetentionDays"], out var configuredDays)
            ? Math.Clamp(configuredDays, 1, 3650)
            : 90;
        var cutoff = today.AddDays(-retentionDays);
        const int batchSize = 500;

        while (true)
        {
            var batch = await db.TaskOutcomeEvents
                .AsNoTracking()
                .Where(e => !e.IsAggregated && e.EventDate < cutoff)
                .OrderBy(e => e.Id)
                .Take(batchSize)
                .ToListAsync(cancellationToken);

            if (batch.Count == 0)
                return;

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            var candidateMisses = batch
                .Where(e => e.Type == TaskOutcomeEventType.Missed)
                .Select(e => e.TaskInstanceKey)
                .Distinct()
                .ToArray();
            var openTaskKeys = candidateMisses.Length == 0
                ? new HashSet<Guid>()
                : await db.Todos
                    .Where(todo => candidateMisses.Contains(todo.TaskInstanceKey) && !todo.IsComplete)
                    .Select(todo => todo.TaskInstanceKey)
                    .ToHashSetAsync(cancellationToken);

            var retainedMissIds = batch
                .Where(e => e.Type == TaskOutcomeEventType.Missed && openTaskKeys.Contains(e.TaskInstanceKey))
                .Select(e => e.Id)
                .ToArray();

            var aggregates = batch
                .GroupBy(e => new
                {
                    e.UserId,
                    e.TaskDefinitionKey,
                    Year = e.EventDate.Year,
                    Month = e.EventDate.Month,
                    GroupKey = e.TodoGroupIdSnapshot ?? 0,
                    e.TodoGroupIdSnapshot,
                    GroupName = e.TodoGroupNameSnapshot ?? string.Empty,
                    e.TaskNameSnapshot,
                    e.Type
                });

            foreach (var group in aggregates)
            {
                await db.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO ""TaskStatsMonthly""
    (""UserId"", ""TaskDefinitionKey"", ""Year"", ""Month"", ""GroupKey"",
     ""TodoGroupIdSnapshot"", ""TodoGroupNameSnapshot"", ""TaskNameSnapshot"", ""Type"",
     ""EventCount"", ""TotalDaysLate"")
VALUES
    ({group.Key.UserId}, {group.Key.TaskDefinitionKey}, {group.Key.Year}, {group.Key.Month}, {group.Key.GroupKey},
     {group.Key.TodoGroupIdSnapshot}, {group.Key.GroupName}, {group.Key.TaskNameSnapshot}, {(int)group.Key.Type},
     {group.Count()}, {group.Sum(e => e.DaysLate ?? 0)})
ON CONFLICT (""UserId"", ""Year"", ""Month"", ""TaskDefinitionKey"", ""Type"", ""GroupKey"", ""TodoGroupNameSnapshot"", ""TaskNameSnapshot"")
DO UPDATE SET
    ""EventCount"" = ""EventCount"" + excluded.""EventCount"",
    ""TotalDaysLate"" = ""TotalDaysLate"" + excluded.""TotalDaysLate"";",
                    cancellationToken);
            }

            var eventIds = batch.Select(e => e.Id).ToArray();
            if (retainedMissIds.Length > 0)
            {
                await db.TaskOutcomeEvents
                    .Where(e => retainedMissIds.Contains(e.Id))
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(e => e.IsAggregated, true)
                        .SetProperty(e => e.TaskNameSnapshot, string.Empty)
                        .SetProperty(e => e.TaskDescriptionSnapshot, (string?)null)
                        .SetProperty(e => e.TodoGroupIdSnapshot, (int?)null)
                        .SetProperty(e => e.TodoGroupNameSnapshot, (string?)null)
                        .SetProperty(e => e.CompletedSubtasksCount, 0)
                        .SetProperty(e => e.SubtasksCount, 0),
                        cancellationToken);
            }

            var deleteIds = eventIds.Except(retainedMissIds).ToArray();
            if (deleteIds.Length > 0)
            {
                await db.TaskOutcomeEvents
                    .Where(e => deleteIds.Contains(e.Id))
                    .ExecuteDeleteAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
    }
}
