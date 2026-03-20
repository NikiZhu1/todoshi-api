namespace DataAccess.Models
{
    public class UserCalendar
    {
        public int UserCalendarId { get; set; }

        public int UserId { get; set; }

        public string Title { get; set; }

        // ics или google
        public string Format { get; set; }

        //если format = ics, то шифровать 
        public string Link { get; set; }
    }
}