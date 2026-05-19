using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using WhoCallTW.Models;

namespace WhoCallTW.Data;

public class PhoneRepository
{
    private readonly AppDbContext _db;

    public PhoneRepository(AppDbContext db) => _db = db;

    // ── 工具方法 ──────────────────────────────────────────────
    public static string Normalize(string phone)
    {
        phone = phone.Trim().Replace("-", "").Replace(" ", "").Replace("(", "").Replace(")", "");
        if (phone.StartsWith("+886")) phone = "0" + phone[4..];
        if (phone.StartsWith("886") && phone.Length >= 11) phone = "0" + phone[3..];
        return phone;
    }

    public static string HashIp(string ip)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(ip + "whocall_tw_salt_9527"));
        return Convert.ToHexString(bytes)[..16].ToLower();
    }

    // ── 查詢 ──────────────────────────────────────────────────
    public Task<PhoneNumber?> GetByPhoneAsync(string phone) =>
        _db.PhoneNumbers.FirstOrDefaultAsync(p => p.Phone == phone);

    public Task<List<Report>> GetRecentReportsAsync(int phoneId, int limit = 15) =>
        _db.Reports
           .Where(r => r.PhoneId == phoneId)
           .OrderByDescending(r => r.CreatedAt)
           .Take(limit)
           .ToListAsync();

    public Task<List<PhoneNumber>> GetTopReportedAsync(int limit = 30) =>
        _db.PhoneNumbers
           .Where(p => p.ReportCount > 0)
           .OrderByDescending(p => p.ReportCount)
           .Take(limit)
           .ToListAsync();

    public async Task<SiteStats> GetStatsAsync() => new SiteStats
    {
        TotalPhones  = await _db.PhoneNumbers.CountAsync(),
        TotalReports = await _db.PhoneNumbers.SumAsync(p => (int?)p.ReportCount) ?? 0,
        ScamCount    = await _db.PhoneNumbers.SumAsync(p => (int?)p.ScamCount)   ?? 0,
    };

    // ── 回報 ──────────────────────────────────────────────────

    /// <summary>同一 IP 是否已在 24 小時內回報過同一支號碼</summary>
    public async Task<bool> HasRecentReportAsync(string phone, string ipHash)
    {
        var p = await _db.PhoneNumbers.FirstOrDefaultAsync(x => x.Phone == phone);
        if (p == null) return false;

        var cutoff = DateTime.UtcNow.AddHours(-24);
        return await _db.Reports.AnyAsync(r =>
            r.PhoneId == p.Id && r.IpHash == ipHash && r.CreatedAt > cutoff);
    }

    /// <summary>同一 IP 在指定時間窗口內的總回報筆數（跨所有號碼）</summary>
    public Task<int> GetRecentReportCountByIpAsync(string ipHash, int windowMinutes) =>
        _db.Reports.CountAsync(r =>
            r.IpHash == ipHash &&
            r.CreatedAt > DateTime.UtcNow.AddMinutes(-windowMinutes));

    public async Task AddReportAsync(string phone, string reportType, string? description, string ipHash, string ip)
    {
        var p = await _db.PhoneNumbers.FirstOrDefaultAsync(x => x.Phone == phone);
        if (p == null)
        {
            p = new PhoneNumber { Phone = phone, Source = ip };
            _db.PhoneNumbers.Add(p);
            await _db.SaveChangesAsync();
        }

        _db.Reports.Add(new Report
        {
            PhoneId     = p.Id,
            ReportType  = reportType,
            Description = description,
            IpHash      = ipHash,
            CreatedAt   = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        await RecalcAsync(p.Id);
    }

    // ── 重算風險等級 ──────────────────────────────────────────
    private async Task RecalcAsync(int phoneId)
    {
        var p = await _db.PhoneNumbers.FindAsync(phoneId);
        if (p == null) return;

        var q = _db.Reports.Where(r => r.PhoneId == phoneId);

        p.ReportCount    = await q.CountAsync();
        p.ScamCount      = await q.CountAsync(r => r.ReportType == "scam");
        p.MarketingCount = await q.CountAsync(r => r.ReportType == "marketing");
        p.HarassCount    = await q.CountAsync(r => r.ReportType == "harass");
        p.SafeCount      = await q.CountAsync(r => r.ReportType == "safe");
        p.FirstReportedAt = await q.MinAsync(r => (DateTime?)r.CreatedAt);
        p.LastReportedAt  = await q.MaxAsync(r => (DateTime?)r.CreatedAt);

        p.RiskLevel = p.ScamCount      >= 1 ? 4
                    : p.HarassCount    >= 3 ? 3
                    : p.MarketingCount >= 3 ? 2
                    : p.SafeCount      >= 3 ? 1
                    : 0;

        await _db.SaveChangesAsync();
    }
}
