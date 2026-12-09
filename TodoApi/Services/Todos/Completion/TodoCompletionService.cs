using TodoApi.Models.Todos;
using TodoApi.Services.RecurringTasks;
using TodoApi.Services.Todos.History;

namespace TodoApi.Services.Todos.Completion;

public sealed class TodoCompletionService(
    ITaskOutcomeService taskOutcomeService,
    IRecurringTaskService recurringTaskService,
    TimeProvider timeProvider) : ITodoCompletionService
{
    public async Task HandleCompletionTransitionAsync(Todo todo, bool wasCompleteBeforeTransition, DateOnly? completedOn = null)
    {
        if (wasCompleteBeforeTransition || !todo.IsComplete)
            return;

        var completedAt = timeProvider.GetLocalNow();
        var completionDate = completedOn ?? DateOnly.FromDateTime(completedAt.DateTime);

        await taskOutcomeService.RecordCompletionAsync(
            todo,
            completionDate,
            completedAt.ToUniversalTime());

        await recurringTaskService.OnTodoCompletedAsync(todo.Id, completionDate);
    }
}
