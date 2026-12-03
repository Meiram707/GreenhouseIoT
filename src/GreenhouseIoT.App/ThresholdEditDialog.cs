using GreenhouseIoT.Domain;

namespace GreenhouseIoT.App;

/// <summary>Маленький модальный диалог для создания/редактирования одной записи ThresholdSetting.</summary>
public class ThresholdEditDialog : Form
{
    private readonly ComboBox _typeCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly NumericUpDown _minBox = new() { Minimum = -100, Maximum = 5000, DecimalPlaces = 1, Width = 180 };
    private readonly NumericUpDown _maxBox = new() { Minimum = -100, Maximum = 5000, DecimalPlaces = 1, Width = 180 };
    private readonly TextBox _descBox = new() { Width = 180 };
    private readonly Guid _existingId;

    public ThresholdSetting? Result { get; private set; }

    public ThresholdEditDialog(ThresholdSetting? existing)
    {
        _existingId = existing?.Id ?? Guid.Empty;

        Text = existing is null ? "Новое правило" : "Изменить правило";
        Width = 380;
        Height = 280;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        _typeCombo.Items.AddRange(Enum.GetNames<SensorType>());
        _typeCombo.SelectedIndex = existing is null ? 0 : (int)existing.SensorType;
        _minBox.Value = (decimal)(existing?.MinValue ?? 0);
        _maxBox.Value = (decimal)(existing?.MaxValue ?? 100);
        _descBox.Text = existing?.Description ?? "";

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            Padding = new Padding(14),
            AutoSize = true,
        };
        layout.Controls.Add(new Label { Text = "Датчик:", AutoSize = true, Padding = new Padding(0, 6, 8, 0) });
        layout.Controls.Add(_typeCombo);
        layout.Controls.Add(new Label { Text = "Мин.:", AutoSize = true, Padding = new Padding(0, 6, 8, 0) });
        layout.Controls.Add(_minBox);
        layout.Controls.Add(new Label { Text = "Макс.:", AutoSize = true, Padding = new Padding(0, 6, 8, 0) });
        layout.Controls.Add(_maxBox);
        layout.Controls.Add(new Label { Text = "Описание:", AutoSize = true, Padding = new Padding(0, 6, 8, 0) });
        layout.Controls.Add(_descBox);
        Controls.Add(layout);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, FlowDirection = FlowDirection.RightToLeft };
        var cancelBtn = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel };
        var okBtn = new Button { Text = "Сохранить" };
        okBtn.Click += (_, _) => TrySave();
        buttons.Controls.Add(cancelBtn);
        buttons.Controls.Add(okBtn);
        Controls.Add(buttons);

        AcceptButton = okBtn;
        CancelButton = cancelBtn;
    }

    private void TrySave()
    {
        var type = Enum.Parse<SensorType>(_typeCombo.SelectedItem!.ToString()!);

        if (_minBox.Value >= _maxBox.Value)
        {
            MessageBox.Show(this, "Минимум должен быть меньше максимума.", "Ошибка ввода",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Result = _existingId == Guid.Empty
            ? new ThresholdSetting(type, (double)_minBox.Value, (double)_maxBox.Value, _descBox.Text)
            : new ThresholdSetting(_existingId, type, (double)_minBox.Value, (double)_maxBox.Value, _descBox.Text);

        DialogResult = DialogResult.OK;
        Close();
    }
}
