using System.ComponentModel.DataAnnotations;

namespace WhoCallTW.Models;

public class ResultViewModel
{
    public PhoneNumber PhoneNumber { get; set; } = new();
    public List<Report> RecentReports { get; set; } = new();
    public bool IsNew { get; set; }
}

public class ReportViewModel
{
    [Required(ErrorMessage = "電話號碼為必填")]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "請選擇回報類型")]
    public string ReportType { get; set; } = "";

    [MaxLength(500, ErrorMessage = "說明最多 500 字")]
    public string? Description { get; set; }
}

public class TopReportedViewModel
{
    public List<PhoneNumber> PhoneNumbers { get; set; } = new();
}

public class SiteStats
{
    public int TotalPhones { get; set; }
    public int TotalReports { get; set; }
    public int ScamCount { get; set; }
}
