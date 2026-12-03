using TodoApi.Models;

public class Todo
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsComplete { get; set; }
    public string? Secret { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int? TodoGroupId { get; set; }
    public TodoGroup? TodoGroup { get; set; }
}