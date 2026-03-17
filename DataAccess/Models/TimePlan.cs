namespace DataAccess.Models
{
    public class TimePlan
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public string Name { get; set; }

        public ICollection<TimeSlot> Slots { get; set; } = new List<TimeSlot>();
    }
}
