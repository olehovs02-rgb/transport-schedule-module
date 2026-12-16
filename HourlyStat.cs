using System.Collections.Generic;

namespace TransportScheduleModule.Models
{
    public class HourlyStat
    {
        public string Hour { get; set; } = string.Empty;
        public int Count { get; set; }
        public bool IsPeak { get; set; }
        public double BarWidth { get; set; }

        public string LabelText
        {
            get
            {
                return IsPeak
                    ? string.Format("{0} рейс(а) - ПИК", Count)
                    : string.Format("{0} рейс(а)", Count);
            }
        }
    }

    public class ScheduleAnalysisResult
    {
        public int TotalTrips { get; set; }
        public double AverageIntervalMinutes { get; set; }
        public string PeakHoursSummary { get; set; } = "-";
        public List<HourlyStat> HourlyStats { get; set; } = new List<HourlyStat>();
    }
}
