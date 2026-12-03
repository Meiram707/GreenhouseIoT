namespace GreenhouseIoT.Domain;

/// <summary>Показание датчика вышло за физически допустимые границы — это неисправность, а не просто "плохое" значение.</summary>
public class SensorOutOfRangeException : Exception
{
    public SensorType SensorType { get; }
    public double Value { get; }

    public SensorOutOfRangeException(SensorType sensorType, double value)
        : base($"Показание датчика {sensorType} вне допустимого физического диапазона: {value:F1}")
    {
        SensorType = sensorType;
        Value = value;
    }
}

/// <summary>Ошибка канала передачи данных между устройством и сервером.</summary>
public class DataTransportException : Exception
{
    public DataTransportException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>Ошибка чтения/записи репозитория (файловой "БД" или SQLite).</summary>
public class RepositoryException : Exception
{
    public RepositoryException(string message, Exception? inner = null) : base(message, inner) { }
}
