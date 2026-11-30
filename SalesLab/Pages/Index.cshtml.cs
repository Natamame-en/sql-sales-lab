using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;

namespace SalesLab.Pages;

public class IndexModel : PageModel
{
    private readonly IConfiguration _config;
    public long OrderCount { get; private set; }

    public IndexModel(IConfiguration config) => _config = config;

    public void OnGet()
    {
        var cs = _config.GetConnectionString("Default");
        using var conn = new NpgsqlConnection(cs);
        conn.Open();
        using var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM orders", conn);
        OrderCount = (long)(cmd.ExecuteScalar() ?? 0L);
    }
}