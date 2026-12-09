using TodoApi.Models.Todos;

namespace TodoApi.Services.Todos.Completion;

public interface ITodoCompletionService
{
    Task HandleCompletionTransitionAsync(Todo todo, bool wasCompleteBeforeTransition, DateOnly? completedOn = null);
}
