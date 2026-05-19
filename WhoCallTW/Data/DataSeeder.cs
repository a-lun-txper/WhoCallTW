using Microsoft.EntityFrameworkCore;
using System.Text;
using WhoCallTW.Models;

namespace WhoCallTW.Data;

public class DataSeeder
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<DataSeeder> _logger;

    public DataSeeder(AppDbContext db, IWebHostEnvironment env, ILogger<DataSeeder> logger)
    {
        _db = db;
        _env = env;
        _logger = logger;
    }

    // ── 啟動時自動執行 ────────────────────────────────────────
    public async Task RunAsync()
    {
        if (await _db.PhoneNumbers.AnyAsync(p => p.Source != null))
            return; // 已匯入過，略過

        var csvPath = Path.Combine(_env.ContentRootPath, "SeedData", "starter_phones.csv");
        if (!File.Exists(csvPath)) return;

        var count = await ImportFromFileAsync(csvPath);
        _logger.LogInformation("初始資料集匯入完成：{Count} 筆號碼", count);
    }

    // ── 從本機 CSV 匯入 ───────────────────────────────────────
    public async Task<ImportResult> ImportFromFileAsync(string filePath)
    {
        var lines = await File.ReadAllLinesAsync(filePath, Encoding.UTF8);
        return await ProcessAsync(lines, Path.GetFileName(filePath));
    }

    // ── 從遠端 URL 匯入（供未來資料集使用）──────────────────
    public async Task<ImportResult> ImportFromUrlAsync(string url)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        var content = await http.GetStringAsync(url);
        var lines = content.ReplaceLineEndings("\n").Split('\n');
        var sourceName = new Uri(url).Segments.LastOrDefault() ?? url;
        return await ProcessAsync(lines, sourceName);
    }

    // ── 核心：解析並寫入資料庫 ────────────────────────────────
    private async Task<ImportResult> ProcessAsync(string[] lines, string sourceName)
    {
        if (lines.Length < 2)
            return new ImportResult(0, 0, "檔案無資料列");

        var headers = ParseCsvLine(lines[0]);
        int phoneIdx = IndexOf(headers, "phone");
        int typeIdx  = IndexOf(headers, "type");
        int descIdx  = IndexOf(headers, "description");

        if (phoneIdx < 0)
            return new ImportResult(0, 0, "找不到 phone 欄位");

        int imported = 0, skipped = 0;

        foreach (var rawLine in lines.Skip(1))
        {
            if (string.IsNullOrWhiteSpace(rawLine)) continue;

            var cols  = ParseCsvLine(rawLine);
            var phone = PhoneRepository.Normalize(SafeGet(cols, phoneIdx));
            if (string.IsNullOrEmpty(phone)) { skipped++; continue; }

            var type  = NormalizeType(SafeGet(cols, typeIdx));
            var desc  = SafeGet(cols, descIdx) is { Length: > 0 } d ? d : null;

            if (await _db.PhoneNumbers.AnyAsync(p => p.Phone == phone)) { skipped++; continue; }

            var entity = BuildPhoneNumber(phone, type, sourceName);
            _db.PhoneNumbers.Add(entity);
            await _db.SaveChangesAsync();

            _db.Reports.Add(new Report
            {
                PhoneId    = entity.Id,
                ReportType = type,
                Description = desc,
                IpHash     = "imported",
                CreatedAt  = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();

            imported++;
        }

        _logger.LogInformation("[{Source}] 匯入 {Imported} 筆，略過 {Skipped} 筆", sourceName, imported, skipped);
        return new ImportResult(imported, skipped, null);
    }

    // ── 建立 PhoneNumber 實體（含初始統計）───────────────────
    private static PhoneNumber BuildPhoneNumber(string phone, string type, string source)
    {
        var now = DateTime.UtcNow;
        return new PhoneNumber
        {
            Phone           = phone,
            Source          = source,
            ReportCount     = 1,
            ScamCount       = type == "scam"      ? 1 : 0,
            MarketingCount  = type == "marketing" ? 1 : 0,
            HarassCount     = type == "harass"    ? 1 : 0,
            SafeCount       = type == "safe"      ? 1 : 0,
            RiskLevel       = type switch { "scam" => 4, "harass" => 3, "marketing" => 2, "safe" => 1, _ => 0 },
            FirstReportedAt = now,
            LastReportedAt  = now
        };
    }

    // ── CSV 解析（支援引號欄位）──────────────────────────────
    private static List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        var sb = new StringBuilder();
        bool inQuote = false;

        foreach (char c in line)
        {
            if (c == '"') { inQuote = !inQuote; continue; }
            if (c == ',' && !inQuote) { result.Add(sb.ToString().Trim()); sb.Clear(); continue; }
            sb.Append(c);
        }
        result.Add(sb.ToString().Trim());
        return result;
    }

    private static int IndexOf(List<string> headers, string name) =>
        headers.FindIndex(h => h.Equals(name, StringComparison.OrdinalIgnoreCase));

    private static string SafeGet(List<string> cols, int idx) =>
        idx >= 0 && idx < cols.Count ? cols[idx] : "";

    private static string NormalizeType(string raw) =>
        raw.ToLower() switch { "scam" => "scam", "marketing" => "marketing", "harass" => "harass", "safe" => "safe", _ => "scam" };
}

public record ImportResult(int Imported, int Skipped, string? Error);
