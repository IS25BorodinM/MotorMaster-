using Microsoft.Data.Sqlite;

namespace MotorMaster;

public static class Database
{
    public static string DbPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MotorMaster", "motormaster.db");

    public static SqliteConnection Open()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DbPath)!);
        var connection = new SqliteConnection($"Data Source={DbPath}");
        connection.Open();
        return connection;
    }

    public static void Initialize()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
PRAGMA foreign_keys = ON;
CREATE TABLE IF NOT EXISTS Customers(
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    FullName TEXT NOT NULL,
    Phone TEXT NOT NULL UNIQUE
);
CREATE TABLE IF NOT EXISTS Vehicles(
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CustomerId INTEGER NOT NULL REFERENCES Customers(Id),
    MakeModel TEXT NOT NULL,
    PlateNumber TEXT NOT NULL UNIQUE
);
CREATE TABLE IF NOT EXISTS Parts(
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL UNIQUE,
    Stock INTEGER NOT NULL DEFAULT 0 CHECK(Stock >= 0),
    Reserved INTEGER NOT NULL DEFAULT 0 CHECK(Reserved >= 0 AND Reserved <= Stock)
);
CREATE TABLE IF NOT EXISTS ServiceWorks(
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL UNIQUE,
    Price REAL NOT NULL CHECK(Price >= 0),
    NormHours REAL NOT NULL CHECK(NormHours >= 0)
);
CREATE TABLE IF NOT EXISTS WorkOrders(
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CustomerId INTEGER NOT NULL REFERENCES Customers(Id),
    VehicleId INTEGER NOT NULL REFERENCES Vehicles(Id),
    Priority TEXT NOT NULL DEFAULT 'Обычный',
    Status TEXT NOT NULL DEFAULT 'Открыт',
    CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE TABLE IF NOT EXISTS WorkOrderParts(
    WorkOrderId INTEGER NOT NULL REFERENCES WorkOrders(Id) ON DELETE CASCADE,
    PartId INTEGER NOT NULL REFERENCES Parts(Id),
    Quantity INTEGER NOT NULL CHECK(Quantity > 0),
    PRIMARY KEY(WorkOrderId, PartId)
);
CREATE INDEX IF NOT EXISTS IX_WorkOrders_Status ON WorkOrders(Status);
CREATE INDEX IF NOT EXISTS IX_Vehicles_PlateNumber ON Vehicles(PlateNumber);
CREATE TRIGGER IF NOT EXISTS TR_WorkOrderPart_Reserve
AFTER INSERT ON WorkOrderParts
BEGIN
    UPDATE Parts SET Reserved = Reserved + NEW.Quantity
    WHERE Id = NEW.PartId AND Stock - Reserved >= NEW.Quantity;
    SELECT CASE WHEN changes() = 0 THEN RAISE(ABORT, 'Недостаточно свободного остатка запчасти') END;
END;
";
        command.ExecuteNonQuery();

        using var seed = connection.CreateCommand();
        seed.CommandText = @"
INSERT OR IGNORE INTO Customers(FullName, Phone) VALUES
('Иванов Иван Иванович', '+7 900 000-00-01'),
('Петров Пётр Сергеевич', '+7 900 000-00-02');
INSERT OR IGNORE INTO Vehicles(CustomerId, MakeModel, PlateNumber) VALUES
(1, 'Toyota Camry', 'А123АА'),
(2, 'Kia Rio', 'В456ВВ');
INSERT OR IGNORE INTO Parts(Name, Stock) VALUES
('Масляный фильтр', 20), ('Тормозные колодки', 12), ('Моторное масло 5W-30', 40);
";
        seed.ExecuteNonQuery();
    }


    public static void AddServiceWork(string name, decimal price, decimal normHours)
    {
        ValidateServiceWork(name, price, normHours);
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO ServiceWorks(Name, Price, NormHours) VALUES($name, $price, $hours);";
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$price", price);
        command.Parameters.AddWithValue("$hours", normHours);
        command.ExecuteNonQuery();
    }

    public static void UpdateServiceWork(int id, string name, decimal price, decimal normHours)
    {
        ValidateServiceWork(name, price, normHours);
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE ServiceWorks SET Name=$name, Price=$price, NormHours=$hours WHERE Id=$id;";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$price", price);
        command.Parameters.AddWithValue("$hours", normHours);
        if (command.ExecuteNonQuery() == 0)
            throw new InvalidOperationException("Услуга не найдена. Обновите прайс-лист и попробуйте снова.");
    }

    public static void DeleteServiceWork(int id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM ServiceWorks WHERE Id=$id;";
        command.Parameters.AddWithValue("$id", id);
        if (command.ExecuteNonQuery() == 0)
            throw new InvalidOperationException("Услуга уже удалена или не найдена.");
    }

    private static void ValidateServiceWork(string name, decimal price, decimal normHours)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Введите наименование услуги.", nameof(name));
        if (name.Trim().Length > 120)
            throw new ArgumentException("Наименование услуги не должно быть длиннее 120 символов.", nameof(name));
        if (price < 0)
            throw new ArgumentOutOfRangeException(nameof(price), "Цена не может быть отрицательной.");
        if (normHours < 0)
            throw new ArgumentOutOfRangeException(nameof(normHours), "Количество нормо-часов не может быть отрицательным.");
    }

    public static void ImportPriceJson(string path)
    {
        var items = System.Text.Json.JsonSerializer.Deserialize<List<PriceItem>>(File.ReadAllText(path))
                    ?? new List<PriceItem>();
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        foreach (var item in items)
        {
            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = @"INSERT INTO ServiceWorks(Name, Price, NormHours)
VALUES($name, $price, $hours)
ON CONFLICT(Name) DO UPDATE SET Price=excluded.Price, NormHours=excluded.NormHours;";
            cmd.Parameters.AddWithValue("$name", item.Name);
            cmd.Parameters.AddWithValue("$price", item.Price);
            cmd.Parameters.AddWithValue("$hours", item.NormHours);
            cmd.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    private sealed record PriceItem(string Name, decimal Price, decimal NormHours);
}
