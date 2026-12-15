namespace MotorMaster;

/// <summary>Окно добавления или редактирования услуги прайс-листа.</summary>
public sealed class ServiceWorkEditorForm : Form
{
    private readonly TextBox _name = new();
    private readonly NumericUpDown _price = new();
    private readonly NumericUpDown _hours = new();

    public string WorkName => _name.Text.Trim();
    public decimal Price => _price.Value;
    public decimal NormHours => _hours.Value;

    public ServiceWorkEditorForm(ServiceWork? work = null)
    {
        var isEdit = work is not null;
        Text = isEdit ? "Изменить услугу" : "Добавить услугу";
        Width = 460;
        Height = 300;
        MinimumSize = new Size(460, 300);
        MaximumSize = new Size(460, 300);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        Font = new Font("Segoe UI", 10F);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 2,
            RowCount = 4,
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _name.Dock = DockStyle.Fill;
        _name.MaxLength = 120;
        _name.PlaceholderText = "Например: Накачать шины";

        ConfigureNumber(_price, 1_000_000m, 2, 100m);
        ConfigureNumber(_hours, 1_000m, 2, 0.1m);

        AddField(layout, 0, "Наименование:", _name);
        AddField(layout, 1, "Цена, руб.:", _price);
        AddField(layout, 2, "Нормо-часы:", _hours);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 8, 0, 0)
        };
        var save = new Button { Text = isEdit ? "Сохранить" : "Добавить", Width = 110, Height = 34, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Отмена", Width = 90, Height = 34, DialogResult = DialogResult.Cancel };
        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_name.Text))
            {
                MessageBox.Show(this, "Введите наименование услуги.", "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                _name.Focus();
            }
        };
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        layout.Controls.Add(buttons, 0, 3);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        AcceptButton = save;
        CancelButton = cancel;

        if (work is not null)
        {
            _name.Text = work.Name;
            _price.Value = Clamp(work.Price, _price.Minimum, _price.Maximum);
            _hours.Value = Clamp(work.Hours, _hours.Minimum, _hours.Maximum);
        }
        else
        {
            _hours.Value = 1m;
        }
    }

    private static void ConfigureNumber(NumericUpDown control, decimal maximum, int decimals, decimal increment)
    {
        control.Dock = DockStyle.Left;
        control.Width = 180;
        control.Minimum = 0;
        control.Maximum = maximum;
        control.DecimalPlaces = decimals;
        control.Increment = increment;
        control.ThousandsSeparator = true;
    }

    private static void AddField(TableLayoutPanel layout, int row, string labelText, Control editor)
    {
        var label = new Label { Text = labelText, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        layout.Controls.Add(label, 0, row);
        layout.Controls.Add(editor, 1, row);
    }

    private static decimal Clamp(decimal value, decimal min, decimal max) => Math.Min(Math.Max(value, min), max);
}
