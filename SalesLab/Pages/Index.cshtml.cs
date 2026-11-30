using Dapper;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalesLab.Data;
using System.Threading.Tasks;

namespace SalesLab.Pages;

public class IndexModel : PageModel
{
    private readonly IConfiguration _config;
    private readonly SalesLabContext _context;

    public IndexModel(SalesLabContext context, IConfiguration config)
    {
        _context = context;
        _config = config;

    }
    public int OrderCount { get; set; }


    public async Task OnGet()
    {
        // 初期接続テスト
        // OrderCount = RequestTest();

        // EF Core経由
        //OrderCount = await _context.Orders.CountAsync();

        // Dapper経由
        OrderCount = await RequestByDapper();
    }

    private int RequestTest()
    {
        var cs = _config.GetConnectionString("Default");
        using var conn = new NpgsqlConnection(cs);
        conn.Open();
        using var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM orders", conn);
        return Convert.ToInt32(cmd.ExecuteScalar() ?? 0L);
    }

    private async Task<int> RequestByDapper()
    {
        var cs = _config.GetConnectionString("Default");
        await using var conn = new NpgsqlConnection(cs);
        return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM orders");
    }
}