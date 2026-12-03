namespace GreenhouseIoT.App.Controls;

/// <summary>Простой мини-график истории значений датчика, отрисованный средствами GDI+.</summary>
public class SensorChartControl : Panel
{
    private readonly Queue<double> _history = new();
    private readonly int _capacity;

    public double MinScale { get; set; }
    public double MaxScale { get; set; } = 100;
    public Color LineColor { get; set; } = Color.FromArgb(0x2F, 0x52, 0x33);

    public SensorChartControl(int capacity = 60)
    {
        _capacity = capacity;
        DoubleBuffered = true;
        BackColor = Color.White;
    }

    public void AddValue(double value)
    {
        _history.Enqueue(value);
        while (_history.Count > _capacity) _history.Dequeue();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_history.Count < 2 || Width <= 0 || Height <= 0) return;

        var points = _history.ToArray();
        float stepX = (float)Width / Math.Max(1, _capacity - 1);
        using var pen = new Pen(LineColor, 2f);

        PointF? prev = null;
        for (int i = 0; i < points.Length; i++)
        {
            float x = i * stepX;
            float t = (float)((points[i] - MinScale) / Math.Max(0.0001, MaxScale - MinScale));
            t = Math.Max(0, Math.Min(1, t));
            float y = Height - t * Height;
            var pt = new PointF(x, y);
            if (prev is not null) e.Graphics.DrawLine(pen, prev.Value, pt);
            prev = pt;
        }
    }
}
