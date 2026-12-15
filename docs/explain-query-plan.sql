-- Примеры анализа плана запросов SQLite. Выполните после запуска приложения.
EXPLAIN QUERY PLAN SELECT * FROM WorkOrders WHERE Status = 'Открыт';
EXPLAIN QUERY PLAN SELECT * FROM Vehicles WHERE PlateNumber = 'А123АА';
