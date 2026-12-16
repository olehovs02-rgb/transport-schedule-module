using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TransportScheduleModule.Models;

namespace TransportScheduleModule.Services
{
    public class ScheduleAnalyzer
    {
        public ScheduleAnalysisResult AnalyzeTrips(IEnumerable<TripItem> trips)
        {
            TimeSpan dummy;
            var departureTimes = trips
                .Select(t => t.DepartureTime)
                .Where(t => TimeSpan.TryParseExact(t, @"hh\:mm", CultureInfo.InvariantCulture, out dummy))
                .ToList();

            var minutes = departureTimes
                .Select(t => TimeSpan.ParseExact(t, @"hh\:mm", CultureInfo.InvariantCulture))
                .Select(ts => (int)ts.TotalMinutes)
                .OrderBy(m => m)
                .ToList();

            double avgInterval = 0;
            if (minutes.Count > 1)
            {
                var intervals = new List<int>();
                for (int i = 0; i < minutes.Count - 1; i++)
                {
                    intervals.Add(minutes[i + 1] - minutes[i]);
                }
                avgInterval = Math.Round(intervals.Average(), 1);
            }

            var hourlyGroups = departureTimes
                .GroupBy(t => t.Substring(0, 2))
                .Select(g => new HourlyStat
                {
                    Hour = g.Key + ":00",
                    Count = g.Count()
                })
                .OrderBy(x => x.Hour)
                .ToList();

            int maxCount = hourlyGroups.Any() ? hourlyGroups.Max(x => x.Count) : 0;
            foreach (var item in hourlyGroups)
            {
                item.IsPeak = maxCount > 0 && item.Count == maxCount;
                item.BarWidth = maxCount > 0 ? Math.Max(40, (double)item.Count / maxCount * 420.0) : 40;
            }

            var peakHours = hourlyGroups.Where(x => x.IsPeak).ToList();
            string peakSummary = peakHours.Any()
                ? string.Join(", ", peakHours.Select(p => string.Format("{0} ({1} рейса)", p.Hour, p.Count)))
                : "Нет данных";

            return new ScheduleAnalysisResult
            {
                TotalTrips = minutes.Count,
                AverageIntervalMinutes = avgInterval,
                PeakHoursSummary = peakSummary,
                HourlyStats = hourlyGroups
            };
        }
    }
}
