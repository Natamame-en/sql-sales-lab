using System.Diagnostics;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;

namespace SalesLab.Pages.Reports;

public class CustomerRankingModel : PageModel
{
    private readonly IConfiguration _config;

    public CustomerRankingModel(IConfiguration config) => _config = config;

    [BindProperty(SupportsGet = true)]
    public int Limit { get; set; } = 10;

    [BindProperty(SupportsGet = true)]
    public string? Region { get; set; }

    public List<RankingRow> Rows { get; set; } = new();
    public long ElapsedMs { get; set; }

    private const string Sql = """
        WITH cus AS (
            SELECT
                c.customer_id,
                c.name,
                c.region,
                COUNT(*) AS order_count,
                SUM(o.total_amount) AS total
            FROM orders o
            JOIN customers c ON o.customer_id = c.customer_id
            WHERE o.status <> 'ƒLƒƒƒ“ƒZƒ‹'
              AND (@Region IS NULL OR c.region = @Region)
            GROUP BY c.customer_id, c.name, c.region
        )
        SELECT
            RANK() OVER (ORDER BY total DESC) AS rank,
            customer_id,
            name,
            region,
            order_count,
            total
        FROM cus
        ORDER BY total DESC
        LIMIT @Limit
        """;

    public async Task OnGet()
    {
        var cs = _config.GetConnectionString("Default");
        await using var conn = new NpgsqlConnection(cs);

        var param = new
        {
            Region = string.IsNullOrEmpty(Region) ? null : Region,
            Limit
        };

        var sw = Stopwatch.StartNew();
        Rows = (await conn.QueryAsync<RankingRow>(Sql, param)).ToList();
        sw.Stop();
        ElapsedMs = sw.ElapsedMilliseconds;
    }
}

public class RankingRow
{
    public long Rank { get; set; }
    public int CustomerId { get; set; }
    public string Name { get; set; } = "";
    public string Region { get; set; } = "";
    public long OrderCount { get; set; }
    public long Total { get; set; }
}