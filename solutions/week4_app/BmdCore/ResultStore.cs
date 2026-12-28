using Microsoft.Data.Sqlite;

namespace BmdCore;

public sealed record SavedResult(long Id, string SubjectId, string MeasuredAtUtc, double MeanBmd, double AreaCm2, double BmcG);

/// 결과를 SQLite 파일에 저장합니다. 대상 번호는 가명만 쓰고 실제 개인정보를 넣지 않습니다.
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
                id INTEGER PRIMARY KEY, subject_id TEXT NOT NULL, measured_at_utc TEXT NOT NULL,
                mean_bmd REAL NOT NULL, area_cm2 REAL NOT NULL, bmc_g REAL NOT NULL)
            """;
        cmd.ExecuteNonQuery();
    }

    public void Save(string subjectId, BmdResult r, DateTime measuredAtUtc)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = """
            INSERT INTO result (subject_id, measured_at_utc, mean_bmd, area_cm2, bmc_g)
            VALUES ($subject, $at, $mean, $area, $bmc)
            """;
        cmd.Parameters.AddWithValue("$subject", subjectId);
        cmd.Parameters.AddWithValue("$at", measuredAtUtc.ToString("O"));
        cmd.Parameters.AddWithValue("$mean", r.MeanBmd);
        cmd.Parameters.AddWithValue("$area", r.AreaCm2);
        cmd.Parameters.AddWithValue("$bmc", r.BmcG);
        cmd.ExecuteNonQuery();
    }

    public List<SavedResult> Recent(int limit = 20)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id, subject_id, measured_at_utc, mean_bmd, area_cm2, bmc_g FROM result ORDER BY id DESC LIMIT $n";
        cmd.Parameters.AddWithValue("$n", limit);
        using var r = cmd.ExecuteReader();
        var list = new List<SavedResult>();
        while (r.Read())
            list.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetDouble(3), r.GetDouble(4), r.GetDouble(5)));
        return list;
    }

    SqliteConnection Open()
    {
        var c = new SqliteConnection(_connection);
        c.Open();
        return c;
    }
}
