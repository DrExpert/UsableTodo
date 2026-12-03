using System.ComponentModel.DataAnnotations;

namespace TodoApi.Models
{
    public class TodoSubtask
    {
        public int Id { get; set; }
        public int TodoId { get; set; }
        public Todo Todo { get; set; } = null!;

        [MaxLength(150)]
        public string Title { get; set; } = string.Empty;
        public bool IsCompleted { get; set; }
        public int SortOrder { get; set; }
    }
}
