using System.ComponentModel;
using GreenhouseIoT.App.Controls;
using GreenhouseIoT.Core.Repositories;
using GreenhouseIoT.Core.Services;
using GreenhouseIoT.Core.Strategies;
using GreenhouseIoT.Core.Transport;
using GreenhouseIoT.Domain;

namespace GreenhouseIoT.App;

public class MainForm : Form
{
    private readonly TcpServerTransport _transport = new(5050);

    private readonly JsonFileRepository<ThresholdSetting> _thresholds =
        new(Path.Combine(AppContext.BaseDirectory, "data", "thresholds.json"));

    private readonly JsonFileRepository<SensorReading> _readingsLog =
        new(Path.Combine(AppContext.BaseDirectory, "data", "readings.json"));

    private readonly AlertService _alertService = new();
    private readonly DecisionEngine _engine;

    private readonly BindingList<SensorReading> _gridData = new();
    private readonly Dictionary<SensorType, Label> _valueLabels = new();
    private readonly Dictionary<SensorType, SensorChartControl> _charts = new();
    private readonly Dictionary<ActuatorType, Label> _actuatorLabels = new();

    private DataGridView _grid = null!;
    private ListBox _alertsList = null!;
    private Label _statusLabel = null!;

    public MainForm()
    {
        Text = "GreenhouseIoT — панель мониторинга теплицы";
        Width = 1200;
        Height = 780;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);

        SeedDefaultThresholds();

        var strategies = new List<IControlStrategy>
        {
            new BelowMinStrategy(SensorType.SoilMoisture, ActuatorType.WaterPump, "низкая влажность почвы"),
            new AboveMaxStrategy(SensorType.Temperature, ActuatorType.Fan, "перегрев"),
            new BelowMinStrategy(SensorType.Temperature, ActuatorType.Heater, "переохлаждение"),
            new BelowMinStrategy(SensorType.Light, ActuatorType.GrowLight, "недостаточно света"),
        };

        _engine = new DecisionEngine(_thresholds, strategies);
        _engine.CommandIssued += OnCommandIssued;
        _engine.AlertIssued += (_, alert) => _alertService.Notify(alert);
        _alertService.AlertRaised += OnAlertRaised;

        BuildLayout();

        _transport.ReadingReceived += OnReadingReceived;
        Load += async (_, _) => await StartServerAsync();
        FormClosing += (_, _) => _transport.Dispose();
    }

    private void SeedDefaultThresholds()
    {
        if (_thresholds.GetAll().Count > 0) return;
        _thresholds.Add(new ThresholdSetting(SensorType.Temperature, 18, 30, "комфортный диапазон для рассады"));
        _thresholds.Add(new ThresholdSetting(SensorType.Humidity, 40, 75, "влажность воздуха"));
        _thresholds.Add(new ThresholdSetting(SensorType.SoilMoisture, 30, 70, "влажность почвы"));
        _thresholds.Add(new ThresholdSetting(SensorType.Light, 150, 800, "освещённость"));
    }

    private async Task StartServerAsync()
    {
        try
        {
            await _transport.StartAsync();
            _statusLabel.Text = "Сервер запущен на порту 5050. Ожидание подключения устройства...";
        }
        catch (DataTransportException ex)
        {
            _statusLabel.Text = $"Ошибка запуска сервера: {ex.Message}";
        }
    }

    private void BuildLayout()
    {
        var topPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 230,
            ColumnCount = 4,
            RowCount = 1,
            Padding = new Padding(10),
        };
        for (int i = 0; i < 4; i++) topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        AddSensorPanel(topPanel, 0, SensorType.Temperature, "Температура, °C", 0, 50);
        AddSensorPanel(topPanel, 1, SensorType.Humidity, "Влажность воздуха, %", 0, 100);
        AddSensorPanel(topPanel, 2, SensorType.SoilMoisture, "Влажность почвы, %", 0, 100);
        AddSensorPanel(topPanel, 3, SensorType.Light, "Освещённость, лк", 0, 1200);

        var actuatorPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(10, 8, 10, 8) };
        foreach (ActuatorType type in Enum.GetValues<ActuatorType>())
        {
            var lbl = new Label
            {
                Text = $"{ActuatorName(type)}: выкл",
                AutoSize = false,
                Width = 180,
                Height = 32,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Gainsboro,
                Margin = new Padding(5, 0, 5, 0),
            };
            _actuatorLabels[type] = lbl;
            actuatorPanel.Controls.Add(lbl);
        }

        var thresholdsBtn = new Button { Text = "Пороговые настройки...", AutoSize = true, Margin = new Padding(25, 3, 5, 0) };
        thresholdsBtn.Click += (_, _) =>
        {
            using var form = new ThresholdSettingsForm(_thresholds);
            form.ShowDialog(this);
        };
        actuatorPanel.Controls.Add(thresholdsBtn);

        _statusLabel = new Label { Dock = DockStyle.Bottom, Height = 26, Text = "Запуск...", Padding = new Padding(8, 5, 0, 0) };

        var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 780 };

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AutoGenerateColumns = true,
            DataSource = _gridData,
        };
        split.Panel1.Controls.Add(_grid);

        var alertsLabel = new Label { Dock = DockStyle.Top, Text = "Оповещения", Height = 24, Font = new Font(Font, FontStyle.Bold) };
        _alertsList = new ListBox { Dock = DockStyle.Fill };
        split.Panel2.Controls.Add(_alertsList);
        split.Panel2.Controls.Add(alertsLabel);

        Controls.Add(split);
        Controls.Add(_statusLabel);
        Controls.Add(actuatorPanel);
        Controls.Add(topPanel);
    }

    private void AddSensorPanel(TableLayoutPanel parent, int col, SensorType type, string title, double min, double max)
    {
        var box = new GroupBox { Text = title, Dock = DockStyle.Fill, Margin = new Padding(5) };

        var valueLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 34,
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Text = "—",
        };
        var chart = new SensorChartControl { Dock = DockStyle.Fill, MinScale = min, MaxScale = max };

        box.Controls.Add(chart);
        box.Controls.Add(valueLabel);

        _valueLabels[type] = valueLabel;
        _charts[type] = chart;
        parent.Controls.Add(box, col, 0);
    }

    private static string ActuatorName(ActuatorType type) => type switch
    {
        ActuatorType.Fan => "Вентилятор",
        ActuatorType.WaterPump => "Насос полива",
        ActuatorType.Heater => "Обогреватель",
        ActuatorType.GrowLight => "Фитолампа",
        _ => type.ToString(),
    };

    private void OnReadingReceived(object? sender, SensorReading reading)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => OnReadingReceived(sender, reading));
            return;
        }

        _statusLabel.Text = $"Устройство на связи · последнее показание {reading.Timestamp:HH:mm:ss}";
        _valueLabels[reading.SensorType].Text = $"{reading.Value:F1} {reading.Unit}";
        _charts[reading.SensorType].AddValue(reading.Value);

        _gridData.Insert(0, reading);
        while (_gridData.Count > 200) _gridData.RemoveAt(_gridData.Count - 1);

        try
        {
            _readingsLog.Add(reading);
        }
        catch (RepositoryException ex)
        {
            _statusLabel.Text = $"Ошибка записи в журнал: {ex.Message}";
        }

        _engine.Process(reading);
    }

    private void OnCommandIssued(object? sender, ActuatorCommand command)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => OnCommandIssued(sender, command));
            return;
        }

        _actuatorLabels[command.Actuator].Text = $"{ActuatorName(command.Actuator)}: {(command.TurnOn ? "ВКЛ" : "выкл")}";
        _actuatorLabels[command.Actuator].BackColor = command.TurnOn ? Color.FromArgb(0xE8, 0xD0, 0x8A) : Color.Gainsboro;

        _ = _transport.SendCommandAsync(command);
    }

    private void OnAlertRaised(object? sender, Alert alert)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => OnAlertRaised(sender, alert));
            return;
        }

        _alertsList.Items.Insert(0, alert.ToString());
        while (_alertsList.Items.Count > 100) _alertsList.Items.RemoveAt(_alertsList.Items.Count - 1);
    }
}
