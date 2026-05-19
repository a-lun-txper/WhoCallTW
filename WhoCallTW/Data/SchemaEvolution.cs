using System.Data;
using Microsoft.EntityFrameworkCore;

namespace WhoCallTW.Data;

/// <summary>
/// EnsureCreated 只建初始 schema，此類負責後續欄位異動。
/// 每次加新欄位：在 ApplyAsync 呼叫 AddColumnIfMissingAsync。
/// </summary>
public static class SchemaEvolution
{
    public static async Task ApplyAsync(AppDbContext db)
    {
        // v1.1：phone_numbers 加入 Source 欄位
        await AddColumnIfMissingAsync(db, "phone_numbers", "Source", "VARCHAR(200) NULL");
    }

    // ── 通用：MySQL 8 相容的欄位存在性檢查 ──────────────────
    private static async Task AddColumnIfMissingAsync(
        AppDbContext db, string table, string column, string definition)
    {
        var conn = db.Database.GetDbConnection();
        bool wasOpen = conn.State == ConnectionState.Open;
        if (!wasOpen) await conn.OpenAsync();

        try
        {
            // 查 INFORMATION_SCHEMA 確認欄位是否已存在
            using var check = conn.CreateCommand();
            check.CommandText = @"
                SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_SCHEMA = DATABASE()
                  AND TABLE_NAME   = @tbl
                  AND COLUMN_NAME  = @col";

            var p1 = check.CreateParameter(); p1.ParameterName = "@tbl"; p1.Value = table;
            var p2 = check.CreateParameter(); p2.ParameterName = "@col"; p2.Value = column;
            check.Parameters.Add(p1);
            check.Parameters.Add(p2);

            var exists = Convert.ToInt64(await check.ExecuteScalarAsync()) > 0;
            if (exists) return;

            // 欄位不存在才執行 ALTER TABLE（標準 MySQL 語法）
            using var alter = conn.CreateCommand();
            alter.CommandText = $"ALTER TABLE `{table}` ADD COLUMN `{column}` {definition}";
            await alter.ExecuteNonQueryAsync();
        }
        finally
        {
            if (!wasOpen) await conn.CloseAsync();
        }
    }
}
