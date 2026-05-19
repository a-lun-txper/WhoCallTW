using Microsoft.AspNetCore.Mvc;
using WhoCallTW.Data;

namespace WhoCallTW.Controllers;

public class AdminController : Controller
{
    private const string SessionKey = "AdminAuth";

    private readonly DataSeeder    _seeder;
    private readonly IConfiguration _config;

    public AdminController(DataSeeder seeder, IConfiguration config)
    {
        _seeder = seeder;
        _config = config;
    }

    private bool IsAuthenticated =>
        HttpContext.Session.GetString(SessionKey) == "1";

    // ── 登入 ──────────────────────────────────────────────────
    [HttpGet]
    public IActionResult Login() =>
        IsAuthenticated ? RedirectToAction("Import") : View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Login(string password)
    {
        var correct = _config["Admin:Password"] ?? "";
        if (password == correct)
        {
            HttpContext.Session.SetString(SessionKey, "1");
            return RedirectToAction("Import");
        }

        ViewBag.Error = "密碼錯誤，請重新輸入。";
        return View();
    }

    // ── 登出 ──────────────────────────────────────────────────
    public IActionResult Logout()
    {
        HttpContext.Session.Remove(SessionKey);
        return RedirectToAction("Login");
    }

    // ── 匯入主頁 ──────────────────────────────────────────────
    public IActionResult Import()
    {
        if (!IsAuthenticated) return RedirectToAction("Login");
        return View();
    }

    // ── 上傳 CSV ──────────────────────────────────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> ImportFile(IFormFile file)
    {
        if (!IsAuthenticated) return RedirectToAction("Login");

        if (file == null || file.Length == 0)
        {
            TempData["ImportError"] = "請選擇 CSV 檔案。";
            return RedirectToAction("Import");
        }
        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            TempData["ImportError"] = "只接受 .csv 格式。";
            return RedirectToAction("Import");
        }

        var tmpPath = Path.GetTempFileName();
        try
        {
            await using (var fs = System.IO.File.Create(tmpPath))
                await file.CopyToAsync(fs);

            var result = await _seeder.ImportFromFileAsync(tmpPath);
            TempData["ImportSuccess"] = result.Error is null
                ? $"匯入完成：新增 {result.Imported} 筆，略過重複 {result.Skipped} 筆。"
                : $"匯入失敗：{result.Error}";
        }
        finally { System.IO.File.Delete(tmpPath); }

        return RedirectToAction("Import");
    }

    // ── 從 URL 匯入 ───────────────────────────────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportUrl(string url)
    {
        if (!IsAuthenticated) return RedirectToAction("Login");

        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out _))
        {
            TempData["ImportError"] = "請輸入有效的 URL。";
            return RedirectToAction("Import");
        }

        try
        {
            var result = await _seeder.ImportFromUrlAsync(url);
            TempData["ImportSuccess"] = result.Error is null
                ? $"匯入完成：新增 {result.Imported} 筆，略過重複 {result.Skipped} 筆。"
                : $"匯入失敗：{result.Error}";
        }
        catch (Exception ex)
        {
            TempData["ImportError"] = $"下載失敗：{ex.Message}";
        }

        return RedirectToAction("Import");
    }
}
