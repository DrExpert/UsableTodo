using TodoApi.Models.Todos;

namespace TodoApi.Models.TodoGroups;

public sealed class TodoGroup
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public List<TodoGroupMember> Members { get; set; } = [];
    public List<Todo> Todos { get; set; } = [];
}
