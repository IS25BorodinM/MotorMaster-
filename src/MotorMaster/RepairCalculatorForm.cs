using System.Globalization;

namespace MotorMaster;

public sealed record RepairPart(string Name, decimal Quantity, decimal UnitPrice)
{
    public decimal Total => decimal.Round(Quantity * UnitPrice, 2, MidpointRounding.AwayFromZero);
}

public sealed record RepairCalculationResult(
    decimal NormHours,
    decimal HourlyRate,
    IReadOnlyList<RepairPart> Parts)
{
    public decimal LabourCost => decimal.Round(NormHours * HourlyRate, 2, MidpointRounding.AwayFromZero);
    public decimal PartsCost => Parts.Sum(part => part.Total);
    public decimal Total => RepairCalculator.Calculate(NormHours, HourlyRate, PartsCost);
}

public sealed class RepairCalculatorForm : Form
{
    private readonly NumericUpDown _normHours = new();
    private readonly NumericUpDown _hourlyRate = new();
    private readonly DataGridView _partsGrid = new();
    private readonly Label _labourValue = new();
    private readonly Label _partsValue = new();
    private readonly Label _totalValue = new();

    public RepairCalculationResult? Result { get; private set; }

    public RepairCalculatorForm()
    {
        Text = "МоторМастер — калькулятор ремонта";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(780, 600);
        Size = new Size(940, 700);
        Font = new Font("Segoe UI", 10F);
        BackColor = Color.FromArgb(245, 247, 250);

        BuildInterface();
        AddPartRow("Запчасти (пример)", 1m, 3500m);
        RecalculatePreview();
    }

    private void BuildInterface()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(18),
            BackColor = BackColor
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 125));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 142));
        Controls.Add(root);

        var header = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(32, 54, 75),
            Padding = new Padding(18, 8, 18, 8)
        };
        header.Controls.Add(new Label
        {
            Text = "РАСЧЁТ СТОИМОСТИ РЕМОНТА",
            Dock = DockStyle.Top,
            Height = 32,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 16F, FontStyle.Bold)
        });
        header.Controls.Add(new Label
        {
            Text = "Укажите трудозатраты и добавьте необходимые запчасти",
            Dock = DockStyle.Bottom,
            Height = 24,
            ForeColor = Color.FromArgb(220, 230, 238),
            Font = new Font("Segoe UI", 9.5F)
        });
        root.Controls.Add(header, 0, 0);

        var labourGroup = new GroupBox
        {
            Text = "Работы",
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            BackColor = Color.White
        };
        var labourLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 2,
            Padding = new Padding(4, 8, 4, 4)
        };
        labourLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
        labourLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        labourLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
        labourLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        labourLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        labourLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        labourLayout.Controls.Add(CreateFieldLabel("Нормо-часы"), 0, 0);
        labourLayout.Controls.Add(CreateFieldLabel("Цена нормо-часа, ₽"), 2, 0);
        ConfigureNumber(_normHours, 2, 0m, 9999m, 2.5m, 0.5m);
        ConfigureNumber(_hourlyRate, 2, 0m, 1000000m, 1800m, 100m);
        labourLayout.Controls.Add(_normHours, 1, 1);
        labourLayout.Controls.Add(_hourlyRate, 3, 1);
        _normHours.ValueChanged += (_, _) => RecalculatePreview();
        _hourlyRate.ValueChanged += (_, _) => RecalculatePreview();
        labourGroup.Controls.Add(labourLayout);
        root.Controls.Add(labourGroup, 0, 1);

        var partsGroup = new GroupBox
        {
            Text = "Запчасти и материалы",
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            BackColor = Color.White
        };
        var partsLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        partsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        partsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 3, 0, 0)
        };
        toolbar.Controls.Add(CreateButton("+ Добавить запчасть", Color.FromArgb(37, 99, 150), (_, _) => AddPartRow("Новая запчасть", 1m, 0m)));
        toolbar.Controls.Add(CreateButton("Удалить выбранную", Color.FromArgb(105, 117, 128), (_, _) => RemoveSelectedPart()));
        toolbar.Controls.Add(new Label
        {
            Text = "Можно изменить пример или добавить свои позиции",
            AutoSize = true,
            ForeColor = Color.FromArgb(100, 110, 120),
            Padding = new Padding(12, 8, 0, 0)
        });
        partsLayout.Controls.Add(toolbar, 0, 0);
        ConfigurePartsGrid();
        partsLayout.Controls.Add(_partsGrid, 0, 1);
        partsGroup.Controls.Add(partsLayout);
        root.Controls.Add(partsGroup, 0, 2);

        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 10, 0, 0)
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        var totals = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3,
            Padding = new Padding(12, 6, 12, 6),
            BackColor = Color.White
        };
        totals.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        totals.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        AddTotalRow(totals, 0, "Стоимость работ:", _labourValue);
        AddTotalRow(totals, 1, "Стоимость запчастей:", _partsValue);
        AddTotalRow(totals, 2, "ИТОГО К ОПЛАТЕ:", _totalValue, true);
        footer.Controls.Add(totals, 0, 0);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = true,
            Padding = new Padding(8, 30, 0, 0)
        };
        var apply = CreateButton("Применить расчёт", Color.FromArgb(28, 132, 85), (_, _) => ApplyCalculation());
        apply.Width = 160;
        var cancel = CreateButton("Закрыть", Color.FromArgb(105, 117, 128), (_, _) => Close());
        cancel.Width = 100;
        actions.Controls.Add(apply);
        actions.Controls.Add(cancel);
        footer.Controls.Add(actions, 1, 0);
        root.Controls.Add(footer, 0, 3);

        AcceptButton = apply;
        CancelButton = cancel;
    }

    private void ConfigurePartsGrid()
    {
        _partsGrid.Dock = DockStyle.Fill;
        _partsGrid.AllowUserToAddRows = false;
        _partsGrid.AllowUserToDeleteRows = false;
        _partsGrid.AllowUserToResizeRows = false;
        _partsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _partsGrid.BackgroundColor = Color.White;
        _partsGrid.BorderStyle = BorderStyle.FixedSingle;
        _partsGrid.RowHeadersVisible = false;
        _partsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _partsGrid.MultiSelect = false;
        _partsGrid.EnableHeadersVisualStyles = false;
        _partsGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(229, 236, 242);
        _partsGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _partsGrid.ColumnHeadersHeight = 38;
        _partsGrid.RowTemplate.Height = 34;
        _partsGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "PartName", HeaderText = "Наименование", FillWeight = 42 });
        _partsGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Quantity", HeaderText = "Количество", FillWeight = 18 });
        _partsGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "UnitPrice", HeaderText = "Цена за ед., ₽", FillWeight = 22 });
        _partsGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "LineTotal", HeaderText = "Сумма, ₽", FillWeight = 22, ReadOnly = true });
        _partsGrid.CellEndEdit += (_, _) => RecalculatePreview();
        _partsGrid.RowsRemoved += (_, _) => RecalculatePreview();
        _partsGrid.DataError += (_, e) => { e.ThrowException = false; };
    }

    private void AddPartRow(string name, decimal quantity, decimal unitPrice)
    {
        var index = _partsGrid.Rows.Add(name, quantity.ToString("0.##", CultureInfo.CurrentCulture), unitPrice.ToString("0.00", CultureInfo.CurrentCulture), "0,00");
        _partsGrid.CurrentCell = _partsGrid.Rows[index].Cells[0];
        RecalculatePreview();
    }

    private void RemoveSelectedPart()
    {
        if (_partsGrid.SelectedRows.Count > 0)
            _partsGrid.Rows.RemoveAt(_partsGrid.SelectedRows[0].Index);
        RecalculatePreview();
    }

    private void RecalculatePreview()
    {
        decimal parts = 0m;
        foreach (DataGridViewRow row in _partsGrid.Rows)
        {
            if (TryReadDecimal(row.Cells["Quantity"].Value, out var quantity) &&
                TryReadDecimal(row.Cells["UnitPrice"].Value, out var price))
            {
                var lineTotal = decimal.Round(quantity * price, 2, MidpointRounding.AwayFromZero);
                row.Cells["LineTotal"].Value = lineTotal.ToString("N2", CultureInfo.CurrentCulture);
                if (quantity >= 0m && price >= 0m) parts += lineTotal;
            }
            else
            {
                row.Cells["LineTotal"].Value = "—";
            }
        }

        var labour = _normHours.Value * _hourlyRate.Value;
        _labourValue.Text = $"{labour:N2} ₽";
        _partsValue.Text = $"{parts:N2} ₽";
        _totalValue.Text = $"{labour + parts:N2} ₽";
    }

    private void ApplyCalculation()
    {
        if (_normHours.Value < 0 || _hourlyRate.Value < 0)
        {
            MessageBox.Show("Значения не могут быть отрицательными.", "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var parts = new List<RepairPart>();
        foreach (DataGridViewRow row in _partsGrid.Rows)
        {
            var name = Convert.ToString(row.Cells["PartName"].Value)?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name) ||
                !TryReadDecimal(row.Cells["Quantity"].Value, out var quantity) ||
                !TryReadDecimal(row.Cells["UnitPrice"].Value, out var price) ||
                quantity <= 0m || price < 0m)
            {
                MessageBox.Show("Проверьте запчасти: у каждой позиции должны быть название, количество больше нуля и цена не меньше нуля.",
                    "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            parts.Add(new RepairPart(name, quantity, price));
        }

        try
        {
            Result = new RepairCalculationResult(_normHours.Value, _hourlyRate.Value, parts);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Не удалось выполнить расчёт", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static bool TryReadDecimal(object? value, out decimal result)
    {
        var text = Convert.ToString(value, CultureInfo.CurrentCulture)?.Trim();
        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out result) ||
               decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out result);
    }

    private static void ConfigureNumber(NumericUpDown control, int decimals, decimal min, decimal max, decimal value, decimal increment)
    {
        control.Dock = DockStyle.Fill;
        control.DecimalPlaces = decimals;
        control.Minimum = min;
        control.Maximum = max;
        control.Value = value;
        control.Increment = increment;
        control.ThousandsSeparator = true;
        control.Font = new Font("Segoe UI", 12F, FontStyle.Regular);
    }

    private static Label CreateFieldLabel(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft,
        ForeColor = Color.FromArgb(62, 73, 84),
        Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
    };

    private static Button CreateButton(string text, Color color, EventHandler click)
    {
        var button = new Button
        {
            Text = text,
            BackColor = color,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderSize = 0 },
            Height = 34,
            AutoSize = true,
            Padding = new Padding(10, 0, 10, 0),
            Margin = new Padding(0, 0, 8, 0),
            Cursor = Cursors.Hand
        };
        button.Click += click;
        return button;
    }

    private static void AddTotalRow(TableLayoutPanel panel, int row, string caption, Label value, bool emphasize = false)
    {
        var color = emphasize ? Color.FromArgb(28, 105, 75) : Color.FromArgb(70, 80, 90);
        var font = new Font("Segoe UI", emphasize ? 11F : 9.5F, emphasize ? FontStyle.Bold : FontStyle.Regular);
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33F));
        panel.Controls.Add(new Label
        {
            Text = caption,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = color,
            Font = font
        }, 0, row);
        value.Dock = DockStyle.Fill;
        value.TextAlign = ContentAlignment.MiddleRight;
        value.ForeColor = color;
        value.Font = font;
        value.Text = "0,00 ₽";
        panel.Controls.Add(value, 1, row);
    }
}
