namespace WebApplication1.DTOs;

public class ToDoCreateDto
{
    public int TimePlanId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public int EstimatedDurationMinutes { get; set; }
    public DateTime EarliestStart { get; set; }
    public DateTime? Deadline { get; set; }
    public bool IsSplittable { get; set; }
    public bool IsPinned { get; set; }
    public int Status { get; set; }
    public int Priority { get; set; }
    public string Color { get; set; } = string.Empty;
}
