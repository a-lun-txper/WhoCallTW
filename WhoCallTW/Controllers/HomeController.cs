using Microsoft.AspNetCore.Mvc;
using WhoCallTW.Data;
using WhoCallTW.Models;

namespace WhoCallTW.Controllers;

public class HomeController : Controller
{
    private readonly PhoneRepository _repo;

    public HomeController(PhoneRepository repo) => _repo = repo;

    public async Task<IActionResult> Index()
    {
        ViewBag.Stats = await _repo.GetStatsAsync();
        ViewBag.TopScam = await _repo.GetTopReportedAsync(5);
        return View();
    }

    [HttpPost]
    public IActionResult Search(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return RedirectToAction("Index");

        var normalized = PhoneRepository.Normalize(phone);
        return RedirectToAction("Result", "Phone", new { phone = normalized });
    }

    public IActionResult Error() => View();
}
