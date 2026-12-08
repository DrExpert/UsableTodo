using System.ComponentModel.DataAnnotations;

namespace TodoApi.Models.Todos;

public class TodoSubtask
{
    public int Id { get; set; }
    public int TodoId { get; set; }
    public Todo Todo { get; set; } = null!;

    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;
    [MaxLength(4000)]
    public string? Description { get; set; }
    public List<TodoAttachment> Attachments { get; set; } = [];
    public bool IsCompleted { get; set; }
    public int SortOrder { get; set; }
}
