using System.Linq;
using System.Windows;
using System.Windows.Controls;
using TransportScheduleModule.Data;
using TransportScheduleModule.Models;
using TransportScheduleModule.Services;

namespace TransportScheduleModule.Views
{
    public partial class AnalysisWindow : Window
    {
        private readonly DatabaseService _db;
        private readonly ScheduleAnalyzer _analyzer;
        private bool _isLoading = true;

        public AnalysisWindow(DatabaseService db, int? initialRouteId, int? initialStopId, string initialDay)
        {
            InitializeComponent();
            _db = db;
            _analyzer = new ScheduleAnalyzer();

            var routes = _db.GetRoutes(includeAllOption: true);
            RouteCombo.ItemsSource = routes;
            RouteCombo.SelectedItem = routes.FirstOrDefault(r => r.Id == (initialRouteId ?? 0)) ?? routes.First();

            var stops = _db.GetStopsByRoute(initialRouteId, includeAllOption: true);
            StopCombo.ItemsSource = stops;
            StopCombo.SelectedItem = stops.FirstOrDefault(s => s.Id == (initialStopId ?? 0)) ?? stops.First();

            if (!string.IsNullOrEmpty(initialDay))
            {
                foreach (ComboBoxItem item in DayCombo.Items)
                {
                    if (item.Content != null && item.Content.ToString() == initialDay)
                    {
                        DayCombo.SelectedItem = item;
                        break;
                    }
                }
            }

            _isLoading = false;
            Recalculate();
        }

        private void RouteCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoading) return;
            var routeItem = RouteCombo.SelectedItem as RouteItem;
            int? routeId = routeItem != null ? (int?)routeItem.Id : null;
            StopCombo.ItemsSource = _db.GetStopsByRoute(routeId, includeAllOption: true);
            StopCombo.SelectedIndex = 0;
            Recalculate();
        }

        private void FilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isLoading) Recalculate();
        }

        private void Recalculate()
        {
            var routeItem = RouteCombo.SelectedItem as RouteItem;
            var stopItem = StopCombo.SelectedItem as StopItem;
            var dayItem = DayCombo.SelectedItem as ComboBoxItem;

            int? routeId = routeItem != null ? (int?)routeItem.Id : null;
            int? stopId = stopItem != null ? (int?)stopItem.Id : null;
            string day = dayItem != null && dayItem.Content != null ? dayItem.Content.ToString() : null;

            var trips = _db.GetTrips(routeId, stopId, day, null);
            var result = _analyzer.AnalyzeTrips(trips);

            TotalTripsText.Text = result.TotalTrips.ToString();
            AvgIntervalText.Text = string.Format("{0} мин", result.AverageIntervalMinutes);
            PeakHourText.Text = result.PeakHoursSummary;
            HourlyItemsControl.ItemsSource = result.HourlyStats;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
