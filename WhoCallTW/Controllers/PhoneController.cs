using Microsoft.AspNetCore.Mvc;
using WhoCallTW.Data;
using WhoCallTW.Models;

namespace WhoCallTW.Controllers;

public class PhoneController : Controller
{
    private readonly PhoneRepository _repo;
    private readonly IConfiguration  _config;

    public PhoneController(PhoneRepository repo, IConfiguration config)
    {
        _repo   = repo;
        _config = config;
    }

    public async Task<IActionResult> Result(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return RedirectToAction("Index", "Home");

        var normalized = PhoneRepository.Normalize(phone);
        var p = await _repo.GetByPhoneAsync(normalized);
        var isNew = p == null;

        if (isNew)
            p = new PhoneNumber { Phone = normalized };

        var reports = p.Id > 0
            ? await _repo.GetRecentReportsAsync(p.Id)
            : new List<Report>();

        return View(new ResultViewModel
        {
            PhoneNumber   = p,
            RecentReports = reports,
            IsNew         = isNew
        });
    }

    [HttpGet]
    public IActionResult Report(string phone) =>
        View(new ReportViewModel { Phone = phone });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Report(ReportViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var ip        = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var ipHash    = PhoneRepository.HashIp(ip);
        var normalized = PhoneRepository.Normalize(model.Phone);

        // ── 頻率限制：同 IP 10 分鐘內最多 N 筆 ──────────────
        int maxReports   = _config.GetValue<int>("RateLimit:MaxReportsPerWindow", 3);
        int windowMinutes = _config.GetValue<int>("RateLimit:WindowMinutes", 10);
        int recentCount  = await _repo.GetRecentReportCountByIpAsync(ipHash, windowMinutes);

        if (recentCount >= maxReports)
        {
            TempData["Error"] = $"您在 {windowMinutes} 分鐘內已回報 {maxReports} 筆電話，請稍後再試。";
            return RedirectToAction("Result", new { phone = normalized });
        }

        // ── 同號碼 24 小時內不重複回報 ───────────────────────
        if (await _repo.HasRecentReportAsync(normalized, ipHash))
        {
            TempData["Error"] = "您今天已回報過此號碼，請明天再試。";
            return RedirectToAction("Result", new { phone = normalized });
        }

        await _repo.AddReportAsync(normalized, model.ReportType, model.Description, ipHash, ip);
        TempData["Success"] = "感謝您的回報！您的資訊將幫助更多人避免詐騙。";
        return RedirectToAction("Result", new { phone = normalized });
    }

    public async Task<IActionResult> TopReported()
    {
        var list = await _repo.GetTopReportedAsync(30);
        return View(new TopReportedViewModel { PhoneNumbers = list });
    }
}
