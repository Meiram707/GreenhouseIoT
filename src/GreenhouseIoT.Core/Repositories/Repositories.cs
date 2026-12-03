using System.Text.Json;
using GreenhouseIoT.Domain;

namespace GreenhouseIoT.Core.Repositories;

/// <summary>
/// Лёгкая файловая "база данных" в формате JSON — работает сразу, без установки
/// СУБД и без доступа в интернет. Реализует тот же интерфейс IRepository&lt;T&gt;,
/// что и SqliteRepository&lt;T&gt; ниже, поэтому переход на "настоящую" БД —
/// это замена одной строки в месте создания репозитория, а не переписывание кода.
/// </summary>
public class JsonFileRepository<T> : IRepository<T> where T : IEntity
{
    private readonly string _filePath;
    private readonly object _lock = new();
    private readonly JsonSerializerOptions _options = new() { WriteIndented = true };

    public JsonFileRepository(string filePath)
    {
        _filePath = filePath;
        if (!File.Exists(_filePath))
        {
            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(_filePath, "[]");
        }
    }

    public IReadOnlyList<T> GetAll()
    {
        lock (_lock)
        {
            try
            {
                var json = File.ReadAllText(_filePath);
                return JsonSerializer.Deserialize<List<T>>(json, _options) ?? new List<T>();
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Не удалось прочитать {_filePath}", ex);
            }
        }
    }

    public T? GetById(Guid id) => GetAll().FirstOrDefault(x => x.Id == id);

    public void Add(T item)
    {
        var all = GetAll().ToList();
        all.Add(item);
        Save(all);
    }

    public void Update(T item)
    {
        var all = GetAll().ToList();
        int idx = all.FindIndex(x => x.Id == item.Id);
        if (idx < 0) throw new RepositoryException($"Запись {item.Id} не найдена");
        all[idx] = item;
        Save(all);
    }

    public void Delete(Guid id)
    {
        var all = GetAll().ToList();
        all.RemoveAll(x => x.Id == id);
        Save(all);
    }

    private void Save(List<T> items)
    {
        lock (_lock)
        {
            try
            {
                File.WriteAllText(_filePath, JsonSerializer.Serialize(items, _options));
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Не удалось записать {_filePath}", ex);
            }
        }
    }
}

// ---------------------------------------------------------------------------
// Требует пакет NuGet: Microsoft.Data.Sqlite
// Раскомментируйте этот класс и добавьте пакет (Visual Studio: правой кнопкой
// по GreenhouseIoT.Core -> Manage NuGet Packages -> Microsoft.Data.Sqlite),
// если для защиты нужна именно SQLite, а не файловый JSON. Остальной код
// проекта менять не придётся — оба репозитория реализуют один интерфейс.
// ---------------------------------------------------------------------------
/*
using Microsoft.Data.Sqlite;

public class SqliteRepository<T> : IRepository<T> where T : IEntity
{
    private readonly string _connectionString;
    private readonly string _table;

    public SqliteRepository(string dbPath, string tableName)
    {
        _connectionString = $"Data Source={dbPath}";
        _table = tableName;
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"CREATE TABLE IF NOT EXISTS {_table} (Id TEXT PRIMARY KEY, Data TEXT NOT NULL)";
        cmd.ExecuteNonQuery();
    }

    public IReadOnlyList<T> GetAll()
    {
        var result = new List<T>();
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT Data FROM {_table}";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var item = System.Text.Json.JsonSerializer.Deserialize<T>(reader.GetString(0));
            if (item != null) result.Add(item);
        }
        return result;
    }

    public T? GetById(Guid id) => GetAll().FirstOrDefault(x => x.Id == id);

    public void Add(T item)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"INSERT INTO {_table} (Id, Data) VALUES ($id, $data)";
        cmd.Parameters.AddWithValue("$id", item.Id.ToString());
        cmd.Parameters.AddWithValue("$data", System.Text.Json.JsonSerializer.Serialize(item));
        cmd.ExecuteNonQuery();
    }

    public void Update(T item)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"UPDATE {_table} SET Data = $data WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", item.Id.ToString());
        cmd.Parameters.AddWithValue("$data", System.Text.Json.JsonSerializer.Serialize(item));
        cmd.ExecuteNonQuery();
    }

    public void Delete(Guid id)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"DELETE FROM {_table} WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id.ToString());
        cmd.ExecuteNonQuery();
    }
}
*/
