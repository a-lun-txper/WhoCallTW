using System.ComponentModel.DataAnnotations.Schema;

namespace WhoCallTW.Models;

public class Report
{
    public int      Id          { get; set; }
    public int      PhoneId     { get; set; }
    public string   ReportType  { get; set; } = "";
    public string?  Description { get; set; }
    public string?  IpHash      { get; set; }
    public DateTime CreatedAt   { get; set; }

    // EF Core 導航屬性
    public PhoneNumber? PhoneNumber { get; set; }

    // ── 計算屬性（不對應 DB 欄位）───────────────────────────
    [NotMapped]
    public string TypeLabel => ReportType switch
    {
        "scam"      => "詐騙",
        "marketing" => "行銷",
        "harass"    => "騷擾",
        "safe"      => "安全",
        _           => "其他"
    };

    [NotMapped]
    public string TypeBadgeClass => ReportType switch
    {
        "scam"      => "badge-scam",
        "marketing" => "badge-marketing",
        "harass"    => "badge-harass",
        "safe"      => "badge-safe",
        _           => "badge-unknown"
    };
}
