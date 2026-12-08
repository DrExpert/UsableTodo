using TodoApi.Models.Todos;
using TodoApi.Services.RecurringTasks;
using TodoApi.Services.Todos.History;

namespace TodoApi.Services.Todos.Completion;

public sealed class TodoCompletionService(
    ITaskOutcomeService taskOutcomeService,
    IRecurringTaskService recurringTaskService,
    TimeProvider timeProvider) : ITodoCompletionService
{
    public async Task HandleCompletionTransitionAsync(Todo todo, bool wasCompleteBeforeTransition)
    {
        if (wasCompleteBeforeTransition || !todo.IsComplete)
            return;

        var completedAt = timeProvider.GetLocalNow();
        var completedOn = DateOnly.FromDateTime(completedAt.DateTime);

        await taskOutcomeService.RecordCompletionAsync(
            todo,
            completedOn,
            completedAt.ToUniversalTime());

        await recurringTaskService.OnTodoCompletedAsync(todo.Id, completedOn);
    }
}
