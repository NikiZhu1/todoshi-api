namespace WebApplication1.DTOs;

public class ScheduledTaskCreateDto
{
    public int TaskId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
}
