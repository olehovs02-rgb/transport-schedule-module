namespace TransportScheduleModule.Models
{
    public class TripItem
    {
        public int Id { get; set; }
        public int RouteId { get; set; }
        public int StopId { get; set; }
        public string DepartureTime { get; set; } = string.Empty;
        public string RouteDisplay { get; set; } = string.Empty;
        public string StopName { get; set; } = string.Empty;
        public string DayOfWeek { get; set; } = string.Empty;
        public string Note { get; set; } = string.Empty;
    }
}
