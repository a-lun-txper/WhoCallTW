using System.ComponentModel.DataAnnotations.Schema;

namespace WhoCallTW.Models;

public class PhoneNumber
{
    public int      Id              { get; set; }
    public string   Phone           { get; set; } = "";
    public int      RiskLevel       { get; set; }
    public int      ReportCount     { get; set; }
    public int      ScamCount       { get; set; }
    public int      MarketingCount  { get; set; }
    public int      HarassCount     { get; set; }
    public int      SafeCount       { get; set; }
    public DateTime? FirstReportedAt { get; set; }
    public DateTime? LastReportedAt  { get; set; }
    public string?   Source          { get; set; }  // null=社群回報；otherwise=匯入來源檔名

    // EF Core 導航屬性
    public ICollection<Report> Reports { get; set; } = new List<Report>();

    // ── 計算屬性（不對應 DB 欄位）───────────────────────────
    [NotMapped]
    public string RiskLabel => RiskLevel switch
    {
        4 => "詐騙電話",
        3 => "騷擾電話",
        2 => "行銷電話",
        1 => "安全號碼",
        _ => "尚無資料"
    };

    [NotMapped]
    public string RiskBadgeClass => RiskLevel switch
    {
        4 => "badge-scam",
        3 => "badge-harass",
        2 => "badge-marketing",
        1 => "badge-safe",
        _ => "badge-unknown"
    };

    [NotMapped]
    public string RiskIcon => RiskLevel switch
    {
        4 => "bi-exclamation-octagon-fill",
        3 => "bi-exclamation-triangle-fill",
        2 => "bi-megaphone-fill",
        1 => "bi-check-circle-fill",
        _ => "bi-question-circle-fill"
    };

    [NotMapped]
    public string DisplayPhone
    {
        get
        {
            if (Phone.Length == 10 && Phone.StartsWith("09"))
                return $"{Phone[..4]}-{Phone[4..7]}-{Phone[7..]}";
            return Phone;
        }
    }
}
