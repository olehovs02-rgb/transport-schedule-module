namespace TransportScheduleModule.Models
{
    public class StopItem
    {
        public int Id { get; set; }
        public string StopName { get; set; } = string.Empty;
        public int RouteId { get; set; }

        public override string ToString()
        {
            return StopName;
        }
    }
}
