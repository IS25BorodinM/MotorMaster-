using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace MotorMaster;

public sealed class MainForm : Form
{
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        RowHeadersVisible = false,
        BackgroundColor = System.Drawing.Color.White,
        BorderStyle = BorderStyle.Fixed3D,
        AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells
    };
    private readonly Label _status = new() { Dock = DockStyle.Bottom, Height = 28, TextAlign = ContentAlignment.MiddleLeft };
    private RepairCalculationResult? _lastCalculation;

    public MainForm()
    {
        Text = "МоторМастер — управление автосервисом";
        Width = 1050;
        Height = 650;
        StartPosition = FormStartPosition.CenterScreen;
        var header = new Label
        {
            Text = "МОТОРМАСТЕР  |  Система управления автосервисом",
            Dock = DockStyle.Top,
            Height = 58,
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16),
            BackColor = System.Drawing.Color.FromArgb(32, 54, 75),
            ForeColor = System.Drawing.Color.White
        };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 100, Padding = new Padding(8), WrapContents = true };
        buttons.Controls.Add(MakeButton("Обновить прайс", ImportPrice));
        buttons.Controls.Add(MakeButton("Показать прайс", LoadPrice));
        buttons.Controls.Add(MakeButton("Добавить услугу", AddServiceWork));
        buttons.Controls.Add(MakeButton("Изменить выбранную", EditServiceWork));
        buttons.Controls.Add(MakeButton("Удалить выбранную", DeleteServiceWork));
        buttons.Controls.Add(MakeButton("Добавить демо-заказ", AddDemoOrder));
        buttons.Controls.Add(MakeButton("Рассчитать ремонт", CalculateRepair));
        buttons.Controls.Add(MakeButton("Создать PDF-акт", ExportPdf));
        Controls.Add(_grid);
        Controls.Add(_status);
        Controls.Add(buttons);
        Controls.Add(header);
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditServiceWork(); };
        LoadPrice();
    }

    private static Button MakeButton(string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 32, Margin = new Padding(4) };
        button.Click += (_, _) =>
        {
            try { action(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        };
        return button;
    }

    private void ImportPrice()
    {
        var answer = MessageBox.Show(
            this,
            "Импорт загрузит исходный прайс из JSON. Для услуг с совпадающими названиями ручные цены и нормо-часы будут заменены значениями из файла. Продолжить?",
            "Обновление прайса",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes) return;

        var path = Path.Combine(AppContext.BaseDirectory, "data", "price.json");
        if (!File.Exists(path)) throw new FileNotFoundException("Не найден файл прайса", path);
        Database.ImportPriceJson(path);
        _status.Text = "Прайс успешно импортирован из JSON.";
        LoadPrice();
    }

    private void LoadPrice()
    {
        using var connection = Database.Open();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, Name AS 'Наименование работы', Price AS 'Цена, руб.', NormHours AS 'Нормо-часы' FROM ServiceWorks ORDER BY Name;";
        using var reader = cmd.ExecuteReader();
        var table = new System.Data.DataTable();
        table.Load(reader);
        _grid.DataSource = table;
        if (_grid.Columns.Contains("Id")) _grid.Columns["Id"].Visible = false;
        _status.Text = $"Работ в прайсе: {table.Rows.Count}. База: {Database.DbPath}";
    }


    private void AddServiceWork()
    {
        using var editor = new ServiceWorkEditorForm();
        if (editor.ShowDialog(this) != DialogResult.OK) return;

        Database.AddServiceWork(editor.WorkName, editor.Price, editor.NormHours);
        LoadPrice();
        _status.Text = $"Добавлена услуга: {editor.WorkName}. Изменения сохранены в SQLite.";
    }

    private void EditServiceWork()
    {
        if (_grid.CurrentRow is null)
        {
            MessageBox.Show(this, "Сначала выберите услугу в таблице.", "Изменение услуги", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var row = _grid.CurrentRow;
        var work = new ServiceWork(
            Convert.ToInt32(row.Cells["Id"].Value),
            Convert.ToString(row.Cells["Наименование работы"].Value) ?? string.Empty,
            Convert.ToDecimal(row.Cells["Цена, руб."].Value),
            Convert.ToDecimal(row.Cells["Нормо-часы"].Value));

        using var editor = new ServiceWorkEditorForm(work);
        if (editor.ShowDialog(this) != DialogResult.OK) return;

        Database.UpdateServiceWork(work.Id, editor.WorkName, editor.Price, editor.NormHours);
        LoadPrice();
        _status.Text = $"Изменена услуга: {editor.WorkName}. Изменения сохранены в SQLite.";
    }

    private void DeleteServiceWork()
    {
        if (_grid.CurrentRow is null)
        {
            MessageBox.Show(this, "Сначала выберите услугу в таблице.", "Удаление услуги", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var id = Convert.ToInt32(_grid.CurrentRow.Cells["Id"].Value);
        var name = Convert.ToString(_grid.CurrentRow.Cells["Наименование работы"].Value) ?? "эту услугу";
        var answer = MessageBox.Show(this, $"Удалить услугу «{name}» из прайса?", "Подтверждение удаления", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        Database.DeleteServiceWork(id);
        LoadPrice();
        _status.Text = $"Услуга «{name}» удалена из прайса.";
    }

    private void AddDemoOrder()
    {
        using var connection = Database.Open();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO WorkOrders(CustomerId, VehicleId, Priority) VALUES(1, 1, 'Срочный'); SELECT last_insert_rowid();";
        var id = Convert.ToInt64(cmd.ExecuteScalar());
        _status.Text = $"Создан демонстрационный заказ-наряд № {id}.";
        MessageBox.Show($"Создан заказ-наряд № {id}.", "МоторМастер");
    }

    private void CalculateRepair()
    {
        using var calculator = new RepairCalculatorForm();
        if (calculator.ShowDialog(this) != DialogResult.OK || calculator.Result is not { } result)
            return;

        _lastCalculation = result;
        _status.Text = $"Расчёт выполнен. К оплате: {result.Total:N2} ₽";
        MessageBox.Show(
            $"Работы: {result.LabourCost:N2} ₽\nЗапчасти: {result.PartsCost:N2} ₽\n\nИтого: {result.Total:N2} ₽",
            "Расчёт стоимости",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void ExportPdf()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var calculation = _lastCalculation ?? new RepairCalculationResult(
            2.5m,
            1800m,
            new[] { new RepairPart("Запчасти (демонстрационный пример)", 1m, 3500m) });
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Akt_MotorMaster.pdf");

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(40);
                page.Header().Text("Акт выполненных работ").FontSize(22).Bold();
                page.Content().Column(col =>
                {
                    col.Item().PaddingTop(20).Text("Автосервис «МоторМастер»").FontSize(14).Bold();
                    col.Item().Text($"Дата: {DateTime.Now:dd.MM.yyyy}");
                    col.Item().PaddingTop(12).Text("Заказчик: Иванов Иван Иванович.");
                    col.Item().Text("Автомобиль: Toyota Camry.");
                    col.Item().PaddingTop(12).Text("Расчёт выполненных работ:").Bold();
                    col.Item().Text($"Работа: {calculation.NormHours:N2} нормо-час. × {calculation.HourlyRate:N2} руб. = {calculation.LabourCost:N2} руб.");
                    col.Item().PaddingTop(8).Text("Запчасти и материалы:").Bold();
                    foreach (var part in calculation.Parts)
                        col.Item().Text($"{part.Name}: {part.Quantity:N2} × {part.UnitPrice:N2} руб. = {part.Total:N2} руб.");
                    col.Item().PaddingTop(8).Text($"Всего запчасти: {calculation.PartsCost:N2} руб.");
                    col.Item().PaddingTop(14).Text($"ИТОГО К ОПЛАТЕ: {calculation.Total:N2} руб.").FontSize(14).Bold();
                });
                page.Footer().AlignCenter().Text("Сформировано программой МоторМастер");
            });
        }).GeneratePdf(path);

        _status.Text = $"PDF сохранён: {path}";
        MessageBox.Show($"Акт сохранён на рабочем столе:\n{path}", "PDF готов");
    }
}
