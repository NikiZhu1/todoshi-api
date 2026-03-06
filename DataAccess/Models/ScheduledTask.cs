namespace DataAccess.Models
{
    public class ScheduledTask
    {
        public int Id { get; set; }

        public int TaskId { get; set; }

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }
    }
}
