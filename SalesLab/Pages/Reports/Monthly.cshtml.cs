using System.Diagnostics;
using Dapper;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;

namespace SalesLab.Pages.Reports;

public class MonthlyModel : PageModel
{
    private readonly IConfiguration _config;

    public MonthlyModel(IConfiguration config) => _config = config;

    public List<MonthlyRow> Rows { get; set; } = new();
    public long ElapsedMs { get; set; }

    private const string Sql = """
        WITH monthly AS (
            SELECT
                DATE_TRUNC('month', order_date) AS month,
                COUNT(*) AS order_count,
                SUM(total_amount) AS sales_total
            FROM orders
            WHERE status <> 'ƒLƒƒƒ“ƒZƒ‹'
            GROUP BY DATE_TRUNC('month', order_date)
        )
        SELECT
            month,
            sales_total,
            order_count,
            ROUND((sales_total - LAG(sales_total) OVER (ORDER BY month)) * 100.0
                  / LAG(sales_total) OVER (ORDER BY month), 1) AS prev_ratio,
            SUM(sales_total) OVER (ORDER BY month) AS cumulative_total
        FROM monthly
        ORDER BY month
        """;

    public async Task OnGet()
    {
        var cs = _config.GetConnectionString("Default");
        await using var conn = new NpgsqlConnection(cs);

        var sw = Stopwatch.StartNew();
        Rows = (await conn.QueryAsync<MonthlyRow>(Sql)).ToList();
        sw.Stop();
        ElapsedMs = sw.ElapsedMilliseconds;
    }
}

public class MonthlyRow
{
    public DateTime Month { get; set; }
    public long SalesTotal { get; set; }
    public long OrderCount { get; set; }
    public decimal? PrevRatio { get; set; }
    public decimal CumulativeTotal { get; set; }
}