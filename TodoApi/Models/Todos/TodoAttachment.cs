using System.ComponentModel.DataAnnotations;

namespace TodoApi.Models.Todos;

public sealed class TodoAttachment
{
    public int Id { get; set; }
    public Guid StorageKey { get; set; }
    public string Extension { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;

    [MaxLength(255)]
    public string FileName { get; set; } = string.Empty;

    public long SizeBytes { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }

    public int? TodoId { get; set; }
    public Todo? Todo { get; set; }

    public int? TodoSubtaskId { get; set; }
    public TodoSubtask? TodoSubtask { get; set; }
}
