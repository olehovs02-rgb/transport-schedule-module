using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using TransportScheduleModule.Models;

namespace TransportScheduleModule.Data
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService()
        {
            string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "transport_schedule.db");
            _connectionString = string.Format("Data Source={0};Version=3;", dbPath);
            InitializeDatabase();
        }

        private SQLiteConnection CreateConnection()
        {
            var connection = new SQLiteConnection(_connectionString);
            connection.Open();
            using (var pragmaCmd = connection.CreateCommand())
            {
                pragmaCmd.CommandText = "PRAGMA foreign_keys = ON;";
                pragmaCmd.ExecuteNonQuery();
            }
            return connection;
        }

        private void InitializeDatabase()
        {
            using (var connection = CreateConnection())
            {
                using (var cmd = connection.CreateCommand())
                {
                    cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Маршруты (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Номер_маршрута VARCHAR(10) NOT NULL,
    Название_маршрута VARCHAR(100) NOT NULL,
    Вид_транспорта VARCHAR(30) NOT NULL
);

CREATE TABLE IF NOT EXISTS Остановки (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Название_остановки VARCHAR(100) NOT NULL,
    Id_маршрута INTEGER NOT NULL,
    FOREIGN KEY (Id_маршрута) REFERENCES Маршруты(Id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS Рейсы (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Id_маршрута INTEGER NOT NULL,
    Id_остановки INTEGER NOT NULL,
    Время_отправления VARCHAR(5) NOT NULL,
    День_недели VARCHAR(15) NOT NULL,
    Примечание VARCHAR(200),
    FOREIGN KEY (Id_маршрута) REFERENCES Маршруты(Id) ON DELETE CASCADE,
    FOREIGN KEY (Id_остановки) REFERENCES Остановки(Id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS idx_trips_route ON Рейсы(Id_маршрута);
CREATE INDEX IF NOT EXISTS idx_trips_stop ON Рейсы(Id_остановки);
CREATE INDEX IF NOT EXISTS idx_trips_day ON Рейсы(День_недели);
";
                    cmd.ExecuteNonQuery();
                }

                using (var checkCmd = connection.CreateCommand())
                {
                    checkCmd.CommandText = "SELECT COUNT(*) FROM Маршруты;";
                    long count = Convert.ToInt64(checkCmd.ExecuteScalar() ?? 0L);
                    if (count == 0)
                    {
                        SeedInitialData(connection);
                    }
                }
            }
        }

        private void SeedInitialData(SQLiteConnection connection)
        {
            using (var transaction = connection.BeginTransaction())
            using (var cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = @"
INSERT INTO Маршруты (Id, Номер_маршрута, Название_маршрута, Вид_транспорта) VALUES
(1, '12', 'Центральный рынок - Вокзал', 'Автобус'),
(2, '4', 'Северо-Западный - Центр', 'Троллейбус'),
(3, '24', 'Южный поселок - Университет', 'Маршрутное такси');

INSERT INTO Остановки (Id, Название_остановки, Id_маршрута) VALUES
(1, 'Центральный рынок', 1),
(2, 'Пл. Победы', 1),
(3, 'Ж/д вокзал', 1),
(4, 'Пл. Победы', 2),
(5, 'Универмаг', 2),
(6, 'Университет', 3);

INSERT INTO Рейсы (Id_маршрута, Id_остановки, Время_отправления, День_недели, Примечание) VALUES
(1, 1, '06:15', 'Будни', 'Ранний рейс'),
(1, 1, '06:45', 'Будни', ''),
(1, 1, '07:10', 'Будни', 'Час пик'),
(1, 1, '07:25', 'Будни', 'Час пик'),
(1, 1, '07:40', 'Будни', 'Час пик'),
(1, 1, '08:00', 'Будни', ''),
(2, 4, '08:30', 'Будни', ''),
(2, 4, '09:00', 'Выходные', ''),
(1, 1, '17:15', 'Будни', 'Вечерний пик'),
(1, 1, '17:30', 'Будни', 'Вечерний пик'),
(1, 2, '07:20', 'Будни', 'Утренний рейс'),
(3, 6, '08:15', 'Будни', '');
";
                cmd.ExecuteNonQuery();
                transaction.Commit();
            }
        }

        public List<RouteItem> GetRoutes(bool includeAllOption = false)
        {
            var list = new List<RouteItem>();
            if (includeAllOption)
            {
                list.Add(new RouteItem { Id = 0, RouteName = "Все маршруты" });
            }

            using (var connection = CreateConnection())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "SELECT Id, Номер_маршрута, Название_маршрута, Вид_транспорта FROM Маршруты ORDER BY CAST(Номер_маршрута AS INTEGER), Номер_маршрута;";
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new RouteItem
                        {
                            Id = reader.GetInt32(0),
                            RouteNumber = reader.GetString(1),
                            RouteName = reader.GetString(2),
                            TransportType = reader.GetString(3)
                        });
                    }
                }
            }
            return list;
        }

        public List<StopItem> GetStopsByRoute(int? routeId = null, bool includeAllOption = false)
        {
            var list = new List<StopItem>();
            if (includeAllOption)
            {
                list.Add(new StopItem { Id = 0, StopName = "Все остановки", RouteId = 0 });
            }

            using (var connection = CreateConnection())
            using (var cmd = connection.CreateCommand())
            {
                if (routeId.HasValue && routeId.Value > 0)
                {
                    cmd.CommandText = "SELECT Id, Название_остановки, Id_маршрута FROM Остановки WHERE Id_маршрута = @routeId ORDER BY Название_остановки;";
                    cmd.Parameters.AddWithValue("@routeId", routeId.Value);
                }
                else
                {
                    cmd.CommandText = "SELECT Id, Название_остановки, Id_маршрута FROM Остановки ORDER BY Название_остановки;";
                }

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new StopItem
                        {
                            Id = reader.GetInt32(0),
                            StopName = reader.GetString(1),
                            RouteId = reader.GetInt32(2)
                        });
                    }
                }
            }
            return list;
        }

        public List<TripItem> GetTrips(int? routeId = null, int? stopId = null, string dayOfWeek = null, string timeFrom = null)
        {
            var list = new List<TripItem>();
            using (var connection = CreateConnection())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = @"
SELECT r.Id, r.Id_маршрута, r.Id_остановки, r.Время_отправления,
       m.Номер_маршрута, m.Название_маршрута, m.Вид_транспорта,
       o.Название_остановки, r.День_недели, COALESCE(r.Примечание, '')
FROM Рейсы r
INNER JOIN Маршруты m ON r.Id_маршрута = m.Id
INNER JOIN Остановки o ON r.Id_остановки = o.Id
WHERE (@routeId IS NULL OR r.Id_маршрута = @routeId)
  AND (@stopId IS NULL OR r.Id_остановки = @stopId)
  AND (@dayOfWeek IS NULL OR r.День_недели = @dayOfWeek)
  AND (@timeFrom IS NULL OR r.Время_отправления >= @timeFrom)
ORDER BY r.Время_отправления ASC;";

                cmd.Parameters.AddWithValue("@routeId", routeId.HasValue && routeId.Value > 0 ? (object)routeId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@stopId", stopId.HasValue && stopId.Value > 0 ? (object)stopId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@dayOfWeek", !string.IsNullOrWhiteSpace(dayOfWeek) && dayOfWeek != "Все дни" ? (object)dayOfWeek : DBNull.Value);
                cmd.Parameters.AddWithValue("@timeFrom", !string.IsNullOrWhiteSpace(timeFrom) ? (object)timeFrom : DBNull.Value);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string routeNum = reader.GetString(4);
                        string routeName = reader.GetString(5);
                        string transportType = reader.GetString(6);

                        list.Add(new TripItem
                        {
                            Id = reader.GetInt32(0),
                            RouteId = reader.GetInt32(1),
                            StopId = reader.GetInt32(2),
                            DepartureTime = reader.GetString(3),
                            RouteDisplay = string.Format("№ {0} - {1} ({2})", routeNum, routeName, transportType),
                            StopName = reader.GetString(7),
                            DayOfWeek = reader.GetString(8),
                            Note = reader.GetString(9)
                        });
                    }
                }
            }
            return list;
        }

        public void AddTrip(TripItem trip)
        {
            using (var connection = CreateConnection())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = @"
INSERT INTO Рейсы (Id_маршрута, Id_остановки, Время_отправления, День_недели, Примечание)
VALUES (@routeId, @stopId, @time, @day, @note);";
                cmd.Parameters.AddWithValue("@routeId", trip.RouteId);
                cmd.Parameters.AddWithValue("@stopId", trip.StopId);
                cmd.Parameters.AddWithValue("@time", trip.DepartureTime);
                cmd.Parameters.AddWithValue("@day", trip.DayOfWeek);
                cmd.Parameters.AddWithValue("@note", string.IsNullOrWhiteSpace(trip.Note) ? (object)DBNull.Value : trip.Note.Trim());
                cmd.ExecuteNonQuery();
            }
        }

        public void UpdateTrip(TripItem trip)
        {
            using (var connection = CreateConnection())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = @"
UPDATE Рейсы
SET Id_маршрута = @routeId,
    Id_остановки = @stopId,
    Время_отправления = @time,
    День_недели = @day,
    Примечание = @note
WHERE Id = @id;";
                cmd.Parameters.AddWithValue("@id", trip.Id);
                cmd.Parameters.AddWithValue("@routeId", trip.RouteId);
                cmd.Parameters.AddWithValue("@stopId", trip.StopId);
                cmd.Parameters.AddWithValue("@time", trip.DepartureTime);
                cmd.Parameters.AddWithValue("@day", trip.DayOfWeek);
                cmd.Parameters.AddWithValue("@note", string.IsNullOrWhiteSpace(trip.Note) ? (object)DBNull.Value : trip.Note.Trim());
                cmd.ExecuteNonQuery();
            }
        }

        public void DeleteTrip(int id)
        {
            using (var connection = CreateConnection())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "DELETE FROM Рейсы WHERE Id = @id;";
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }
    }
}
