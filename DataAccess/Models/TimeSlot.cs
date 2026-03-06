namespace DataAccess.Models
{
    public class TimeSlot
    {
        public int Id { get; set; }

        public int TimePlanId { get; set; }

        /// <summary>
        /// Day of week: 0-6
        /// </summary>
        public int DayOfWeek { get; set; }

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }
    }
}
