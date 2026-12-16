using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using TransportScheduleModule.Data;
using TransportScheduleModule.Models;

namespace TransportScheduleModule.Views
{
    public partial class TripEditWindow : Window
    {
        private readonly DatabaseService _db;
        private readonly TripItem _editingTrip;

        public TripEditWindow(DatabaseService db, TripItem tripToEdit = null)
        {
            InitializeComponent();
            _db = db;
            _editingTrip = tripToEdit;

            var routes = _db.GetRoutes(includeAllOption: false);
            RouteCombo.ItemsSource = routes;

            if (_editingTrip != null)
            {
                Title = "Редактирование записи о рейсе";
                HeaderTitleText.Text = "Редактирование записи о рейсе";
                SaveButton.Content = "Сохранить";

                var route = routes.FirstOrDefault(r => r.Id == _editingTrip.RouteId);
                RouteCombo.SelectedItem = route;

                var stops = _db.GetStopsByRoute(_editingTrip.RouteId, includeAllOption: false);
                StopCombo.ItemsSource = stops;
                StopCombo.SelectedItem = stops.FirstOrDefault(s => s.Id == _editingTrip.StopId);

                TimeTextBox.Text = _editingTrip.DepartureTime;
                DayCombo.Text = _editingTrip.DayOfWeek;
                NoteTextBox.Text = _editingTrip.Note;
            }
            else if (routes.Any())
            {
                RouteCombo.SelectedIndex = 0;
            }
        }

        private void RouteCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedRoute = RouteCombo.SelectedItem as RouteItem;
            if (selectedRoute != null)
            {
                var stops = _db.GetStopsByRoute(selectedRoute.Id, includeAllOption: false);
                StopCombo.ItemsSource = stops;
                if (stops.Any())
                {
                    StopCombo.SelectedIndex = 0;
                }
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedRoute = RouteCombo.SelectedItem as RouteItem;
            if (selectedRoute == null)
            {
                MessageBox.Show("Выберите маршрут из списка.", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var selectedStop = StopCombo.SelectedItem as StopItem;
            if (selectedStop == null)
            {
                MessageBox.Show("Выберите остановку из списка.", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string rawTime = TimeTextBox.Text.Trim();
            TimeSpan dummy;
            if (!TimeSpan.TryParseExact(rawTime, @"hh\:mm", CultureInfo.InvariantCulture, out dummy))
            {
                MessageBox.Show("Введите корректное время отправления в формате ЧЧ:ММ (например, 07:55).",
                    "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string dayText = DayCombo.Text.Trim();
            if (string.IsNullOrWhiteSpace(dayText))
            {
                MessageBox.Show("Укажите день недели.", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_editingTrip == null)
            {
                _db.AddTrip(new TripItem
                {
                    RouteId = selectedRoute.Id,
                    StopId = selectedStop.Id,
                    DepartureTime = rawTime,
                    DayOfWeek = dayText,
                    Note = NoteTextBox.Text
                });
            }
            else
            {
                _editingTrip.RouteId = selectedRoute.Id;
                _editingTrip.StopId = selectedStop.Id;
                _editingTrip.DepartureTime = rawTime;
                _editingTrip.DayOfWeek = dayText;
                _editingTrip.Note = NoteTextBox.Text;
                _db.UpdateTrip(_editingTrip);
            }

            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
