using System.ComponentModel.DataAnnotations;
using TodoApi.Models;

public class Todo
{
    public int Id { get; set; }
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    public bool IsComplete { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int? TodoGroupId { get; set; }
    public TodoGroup? TodoGroup { get; set; }

    public DateOnly? StartDate { get; set; }
    public DateOnly? DueDate { get; set; }

    public List<TodoSubtask> Subtasks { get; set; } = [];

}