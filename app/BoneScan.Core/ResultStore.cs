using Microsoft.Data.Sqlite;

namespace BoneScan.Core;

public sealed record SavedResult(long Id, string ScanName, string MeasuredAtUtc, double PeakScore, int Row, int Col, double Threshold)
{
    public bool BoneSuspected => PeakScore > Threshold;
}

/// 결과를 SQLite 파일에 저장합니다. 나중에 판정을 다시 확인할 수 있게 임계값도 함께 남깁니다.
public sealed class ResultStore
{
    readonly string _connection;

    public ResultStore(string path)
    {
        _connection = new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS result (
                id INTEGER PRIMARY KEY, scan_name TEXT NOT NULL, measured_at_utc TEXT NOT NULL,
                peak_score REAL NOT NULL, peak_row INTEGER NOT NULL, peak_col INTEGER NOT NULL, threshold REAL NOT NULL)
            """;
        cmd.ExecuteNonQuery();
    }

    public void Save(string scanName, Analysis a, DateTime measuredAtUtc)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = """
            INSERT INTO result (scan_name, measured_at_utc, peak_score, peak_row, peak_col, threshold)
            VALUES ($name, $at, $peak, $row, $col, $threshold)
            """;
        cmd.Parameters.AddWithValue("$name", scanName);
        cmd.Parameters.AddWithValue("$at", measuredAtUtc.ToString("O"));
        cmd.Parameters.AddWithValue("$peak", a.PeakScore);
        cmd.Parameters.AddWithValue("$row", a.Row);
        cmd.Parameters.AddWithValue("$col", a.Col);
        cmd.Parameters.AddWithValue("$threshold", a.Threshold);
        cmd.ExecuteNonQuery();
    }

    public List<SavedResult> Recent(int limit = 20)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = """
            SELECT id, scan_name, measured_at_utc, peak_score, peak_row, peak_col, threshold
            FROM result ORDER BY id DESC LIMIT $n
            """;
        cmd.Parameters.AddWithValue("$n", limit);
        using var r = cmd.ExecuteReader();
        var list = new List<SavedResult>();
        while (r.Read())
            list.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetDouble(3), r.GetInt32(4), r.GetInt32(5), r.GetDouble(6)));
        return list;
    }

    SqliteConnection Open()
    {
        var c = new SqliteConnection(_connection);
        c.Open();
        return c;
    }
}
