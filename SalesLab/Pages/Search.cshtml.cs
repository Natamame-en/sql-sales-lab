using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;
using System.Diagnostics;

public class SearchModel : PageModel
{
    private readonly IConfiguration _config;
    public SearchModel(IConfiguration config) => _config = config;

    public static readonly string[] AllRegions =
    { "北海道", "東北", "関東", "中部", "近畿", "中国", "四国", "九州"};
    public static readonly string[] AllStatuses =
    { "完了", "出荷済", "処理中", "キャンセル"};

    [BindProperty]
    public string? Region { get; set; }

    [BindProperty]
    public DateOnly? DateFrom { get; set; }

    [BindProperty]
    public DateOnly? DateTo { get; set; }

    [BindProperty]
    public List<string> Statuses { get; set; } = new();

    [BindProperty]
    public int? MinAmount { get; set; }

    public List<SearchRow> Results { get; set; } = new();
    public long ElapsedMs { get; set; }
    public int TotalCount { get; set; }

    public async Task OnGetAsync()
    {
        var connStr = _config.GetConnectionString("Default");
        await using var conn = new NpgsqlConnection(connStr);

        var maxDate = await conn.ExecuteScalarAsync<DateOnly?>(
        "SELECT MAX(order_date) FROM orders");
        if (maxDate.HasValue)
        {
            DateTo = maxDate.Value;
            DateFrom = maxDate.Value.AddDays(-30);
        }
        Statuses = AllStatuses.Where(s => s != "キャンセル").ToList();

        await SearchAsync();
    }

    public async Task OnPostAsync()
    {
        await SearchAsync();
    }

    private async Task SearchAsync()
    {
        var conditions = new List<string>();
        var param = new DynamicParameters();

        if (!string.IsNullOrEmpty(Region))
        {
            conditions.Add("c.region = @Region");
            param.Add("Region", Region);
        }
        if (DateFrom.HasValue)
        {
            conditions.Add("o.order_date >= @DateFrom");
            param.Add("DateFrom", DateFrom.Value);
        }
        if (DateTo.HasValue)
        {
            conditions.Add("o.order_date <= @DateTo");
            param.Add("DateTo", DateTo.Value);
        }
        if (Statuses.Count > 0)
        {
            conditions.Add("o.status = ANY(@Statuses)");
            param.Add("Statuses", Statuses);
        }
        else
        {
            // ステータス全て未チェック = 該当なしとして扱う
            conditions.Add("1 = 0");
        }
        if (MinAmount.HasValue)
        {
            conditions.Add("o.total_amount >= @MinAmount");
            param.Add("MinAmount", MinAmount.Value);
        }

        var where = conditions.Count > 0
        ? "WHERE " + string.Join(" AND ", conditions)
        : "";

        var sql = $"""
            SELECT o.order_id, o.order_date, c.name AS customer_name, c.region,
                o.status, o.total_amount
            FROM orders o
            JOIN customers c ON c.customer_id = o.customer_id
            {where}
            ORDER BY o.order_date DESC, o.order_id DESC
            LIMIT 100
            """;

        var countSql = $"""
            SELECT COUNT(*)
            FROM orders o
            JOIN customers c ON c.customer_id = o.customer_id
            {where}
            """;

        var connStr = _config.GetConnectionString("Default");
        await using var conn = new NpgsqlConnection(connStr);

        var sw = Stopwatch.StartNew();
        TotalCount = await conn.ExecuteScalarAsync<int>(countSql, param);
        Results = (await conn.QueryAsync<SearchRow>(sql, param)).AsList();
        sw.Stop();
        ElapsedMs = sw.ElapsedMilliseconds;
    }

    public class SearchRow
    {
        public int OrderId { get; set; }
        public DateOnly OrderDate { get; set; }
        public string CustomerName { get; set; } = "";
        public string Region { get; set; } = "";
        public string Status { get; set; } = "";
        public int TotalAmount { get; set; }
    }
}