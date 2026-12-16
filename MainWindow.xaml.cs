using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using TransportScheduleModule.Data;
using TransportScheduleModule.Models;
using TransportScheduleModule.Views;

namespace TransportScheduleModule
{
    public partial class MainWindow : Window
    {
        private readonly DatabaseService _db;
        private bool _isInitializing = true;

        public MainWindow()
        {
            InitializeComponent();
            _db = new DatabaseService();
            LoadFilterLists();
            _isInitializing = false;
            RefreshTrips();
        }

        private void LoadFilterLists()
        {
            RouteFilterCombo.ItemsSource = _db.GetRoutes(includeAllOption: true);
            RouteFilterCombo.SelectedIndex = 0;

            StopFilterCombo.ItemsSource = _db.GetStopsByRoute(null, includeAllOption: true);
            StopFilterCombo.SelectedIndex = 0;
        }

        private void RefreshTrips()
        {
            if (_isInitializing) return;

            var routeItem = RouteFilterCombo.SelectedItem as RouteItem;
            var stopItem = StopFilterCombo.SelectedItem as StopItem;
            var dayItem = DayFilterCombo.SelectedItem as ComboBoxItem;

            int? routeId = routeItem != null ? (int?)routeItem.Id : null;
            int? stopId = stopItem != null ? (int?)stopItem.Id : null;
            string day = dayItem != null && dayItem.Content != null ? dayItem.Content.ToString() : null;

            string timeFrom = null;
            string rawTime = TimeFromTextBox.Text.Trim();
            TimeSpan parsed;
            if (!string.IsNullOrEmpty(rawTime) &&
                TimeSpan.TryParseExact(rawTime, @"hh\:mm", CultureInfo.InvariantCulture, out parsed))
            {
                timeFrom = rawTime;
            }

            TripsDataGrid.ItemsSource = _db.GetTrips(routeId, stopId, day, timeFrom);
        }

        private void RouteFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;

            var routeItem = RouteFilterCombo.SelectedItem as RouteItem;
            int? selectedRouteId = routeItem != null ? (int?)routeItem.Id : null;
            StopFilterCombo.ItemsSource = _db.GetStopsByRoute(selectedRouteId, includeAllOption: true);
            StopFilterCombo.SelectedIndex = 0;
            RefreshTrips();
        }

        private void Filter_Changed(object sender, SelectionChangedEventArgs e)
        {
            RefreshTrips();
        }

        private void TimeFromTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            RefreshTrips();
        }

        private void ResetFiltersButton_Click(object sender, RoutedEventArgs e)
        {
            _isInitializing = true;
            RouteFilterCombo.SelectedIndex = 0;
            StopFilterCombo.ItemsSource = _db.GetStopsByRoute(null, includeAllOption: true);
            StopFilterCombo.SelectedIndex = 0;
            DayFilterCombo.SelectedIndex = 0;
            TimeFromTextBox.Text = "00:00";
            _isInitializing = false;
            RefreshTrips();
        }

        private void AddTripButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new TripEditWindow(_db) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                RefreshTrips();
            }
        }

        private void EditTripButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedTrip = TripsDataGrid.SelectedItem as TripItem;
            if (selectedTrip == null)
            {
                MessageBox.Show("Выберите рейс в таблице для редактирования.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new TripEditWindow(_db, selectedTrip) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                RefreshTrips();
            }
        }

        private void DeleteTripButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedTrip = TripsDataGrid.SelectedItem as TripItem;
            if (selectedTrip == null)
            {
                MessageBox.Show("Выберите рейс в таблице для удаления.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirm = MessageBox.Show(
                string.Format("Удалить рейс на {0} ({1}, ост. {2})?", selectedTrip.DepartureTime, selectedTrip.RouteDisplay, selectedTrip.StopName),
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm == MessageBoxResult.Yes)
            {
                _db.DeleteTrip(selectedTrip.Id);
                RefreshTrips();
            }
        }

        private void AnalyzeButton_Click(object sender, RoutedEventArgs e)
        {
            var routeItem = RouteFilterCombo.SelectedItem as RouteItem;
            var stopItem = StopFilterCombo.SelectedItem as StopItem;
            var dayItem = DayFilterCombo.SelectedItem as ComboBoxItem;

            int? routeId = routeItem != null ? (int?)routeItem.Id : null;
            int? stopId = stopItem != null ? (int?)stopItem.Id : null;
            string day = dayItem != null && dayItem.Content != null ? dayItem.Content.ToString() : null;

            var analysisWindow = new AnalysisWindow(_db, routeId, stopId, day) { Owner = this };
            analysisWindow.ShowDialog();
        }
    }
}
