namespace TransportScheduleModule.Models
{
    public class RouteItem
    {
        public int Id { get; set; }
        public string RouteNumber { get; set; } = string.Empty;
        public string RouteName { get; set; } = string.Empty;
        public string TransportType { get; set; } = string.Empty;

        public string DisplayTitle
        {
            get
            {
                return Id == 0
                    ? "Все маршруты"
                    : string.Format("№ {0} - {1} ({2})", RouteNumber, RouteName, TransportType);
            }
        }

        public override string ToString()
        {
            return DisplayTitle;
        }
    }
}
