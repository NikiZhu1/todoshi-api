namespace WebApplication1.DTOs;

public class TimeSlotCreateDto
{
    public int DayOfWeek { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
}
