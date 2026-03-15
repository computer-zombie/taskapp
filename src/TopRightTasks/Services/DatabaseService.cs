using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using TopRightTasks.Models;

namespace TopRightTasks.Services;

public sealed class DatabaseService : IDisposable
{
    private readonly SqliteConnection _conn;
    private static readonly string DbPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                     "TopRightTasks", "tasks.db");

    public DatabaseService()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DbPath)!);
        _conn = new SqliteConnection($"Data Source={DbPath}");
        _conn.Open();
        EnsureSchema();
    }

    private void EnsureSchema()
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS tasks (
              id INTEGER PRIMARY KEY AUTOINCREMENT,
              title TEXT NOT NULL,
              start_datetime TEXT NOT NULL,
              end_datetime TEXT NOT NULL,
              enabled INTEGER NOT NULL DEFAULT 1,
              is_recurring INTEGER NOT NULL DEFAULT 0,
              recurrence_type TEXT,
              recurrence_days TEXT,
              recurrence_end TEXT,
              color TEXT DEFAULT '#FF0078D7',
              order_index INTEGER DEFAULT 0
            );
            CREATE INDEX IF NOT EXISTS idx_tasks_time ON tasks(start_datetime, end_datetime);
            CREATE TABLE IF NOT EXISTS settings (
              key TEXT PRIMARY KEY,
              value TEXT
            );
            """;
        cmd.ExecuteNonQuery();
    }

    public List<TaskItem> LoadAllTasks()
    {
        var list = new List<TaskItem>();
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM tasks ORDER BY order_index, start_datetime";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(MapRow(reader));
        }
        return list;
    }

    public int InsertTask(TaskItem t)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO tasks (title,start_datetime,end_datetime,enabled,is_recurring,
                               recurrence_type,recurrence_days,recurrence_end,color,order_index)
            VALUES ($title,$start,$end,$enabled,$recurring,$rtype,$rdays,$rend,$color,$order);
            SELECT last_insert_rowid();
            """;
        BindParams(cmd, t);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void UpdateTask(TaskItem t)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = """
            UPDATE tasks SET title=$title, start_datetime=$start, end_datetime=$end,
              enabled=$enabled, is_recurring=$recurring, recurrence_type=$rtype,
              recurrence_days=$rdays, recurrence_end=$rend, color=$color, order_index=$order
            WHERE id=$id
            """;
        cmd.Parameters.AddWithValue("$id", t.Id);
        BindParams(cmd, t);
        cmd.ExecuteNonQuery();
    }

    public void DeleteTask(int id)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "DELETE FROM tasks WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void UpdateEndTime(int id, DateTime newEnd)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "UPDATE tasks SET end_datetime=$end WHERE id=$id";
        cmd.Parameters.AddWithValue("$end", newEnd.ToString("o"));
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public string? GetSetting(string key)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "SELECT value FROM settings WHERE key=$k";
        cmd.Parameters.AddWithValue("$k", key);
        return cmd.ExecuteScalar() as string;
    }

    public void SetSetting(string key, string value)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "INSERT OR REPLACE INTO settings(key,value) VALUES($k,$v)";
        cmd.Parameters.AddWithValue("$k", key);
        cmd.Parameters.AddWithValue("$v", value);
        cmd.ExecuteNonQuery();
    }

    private static void BindParams(SqliteCommand cmd, TaskItem t)
    {
        cmd.Parameters.AddWithValue("$title", t.Title);
        cmd.Parameters.AddWithValue("$start", t.Start.ToString("o"));
        cmd.Parameters.AddWithValue("$end", t.End.ToString("o"));
        cmd.Parameters.AddWithValue("$enabled", t.Enabled ? 1 : 0);
        cmd.Parameters.AddWithValue("$recurring", t.IsRecurring ? 1 : 0);
        cmd.Parameters.AddWithValue("$rtype", (object?)t.RecurrenceType ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$rdays",
            t.RecurrenceDays.Count > 0
                ? JsonSerializer.Serialize(t.RecurrenceDays)
                : (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$rend",
            t.RecurrenceEnd.HasValue ? t.RecurrenceEnd.Value.ToString("o") : (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$color", t.Color);
        cmd.Parameters.AddWithValue("$order", t.OrderIndex);
    }

    private static TaskItem MapRow(SqliteDataReader r)
    {
        var item = new TaskItem
        {
            Id          = r.GetInt32(r.GetOrdinal("id")),
            Title       = r.GetString(r.GetOrdinal("title")),
            Start       = DateTime.Parse(r.GetString(r.GetOrdinal("start_datetime"))),
            End         = DateTime.Parse(r.GetString(r.GetOrdinal("end_datetime"))),
            Enabled     = r.GetInt32(r.GetOrdinal("enabled")) != 0,
            IsRecurring = r.GetInt32(r.GetOrdinal("is_recurring")) != 0,
            Color       = r.IsDBNull(r.GetOrdinal("color")) ? "#FF0078D7" : r.GetString(r.GetOrdinal("color")),
            OrderIndex  = r.IsDBNull(r.GetOrdinal("order_index")) ? 0 : r.GetInt32(r.GetOrdinal("order_index")),
        };

        int rtIdx = r.GetOrdinal("recurrence_type");
        if (!r.IsDBNull(rtIdx)) item.RecurrenceType = r.GetString(rtIdx);

        int rdIdx = r.GetOrdinal("recurrence_days");
        if (!r.IsDBNull(rdIdx))
        {
            var json = r.GetString(rdIdx);
            item.RecurrenceDays = JsonSerializer.Deserialize<List<string>>(json) ?? new();
        }

        int reIdx = r.GetOrdinal("recurrence_end");
        if (!r.IsDBNull(reIdx)) item.RecurrenceEnd = DateTime.Parse(r.GetString(reIdx));

        return item;
    }

    public void Dispose() => _conn.Dispose();
}
