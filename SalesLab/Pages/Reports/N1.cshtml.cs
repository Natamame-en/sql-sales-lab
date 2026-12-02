using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SalesLab.Data;
using System.Diagnostics;

namespace SalesLab.Pages.Reports
{
    public class N1Model : PageModel
    {
        private readonly IConfiguration _config;
        public List<MethodResult> Results { get; set; } = new();

        public N1Model(IConfiguration config)
        {
            _config = config;
        }


        public async Task OnGet()
        {
            Results.Clear();
            Results.Add(await AsyncLoad());
            Results.Add(await AsyncLoadWithInclude());
        }

        // 方式A（明示的読み込み）
        private async Task<MethodResult> AsyncLoad()
        {
            var counter = 0;
            var options = new DbContextOptionsBuilder<SalesLabContext>()
                .UseNpgsql(_config.GetConnectionString("Default"))
                .LogTo(msg =>
                {
                    if (msg.Contains("Executed DbCommand")) counter++;
                }, LogLevel.Information)
                .Options;

            await using var context = new SalesLabContext(options);

            // 計測開始
            var sw = Stopwatch.StartNew();
            var orders = await context.Orders
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.OrderId)
                .Take(100)
                .ToListAsync();

            foreach (var order in orders)
            {
                await context.Entry(order).Collection(o => o.Items).LoadAsync();
            }
            sw.Stop();

            return new MethodResult
            {
                Name = "方式A（明示的読み込み）",
                ElapsedMs = sw.ElapsedMilliseconds,
                QueryCount = counter,
                OrderCount = orders.Count,
                ItemCount = orders.Sum(o => o.Items.Count)
            };
        }

        // 方式B（一括読み込み）
        private async Task<MethodResult> AsyncLoadWithInclude()
        {
            var counter = 0;
            var options = new DbContextOptionsBuilder<SalesLabContext>()
                .UseNpgsql(_config.GetConnectionString("Default"))
                .LogTo(msg =>
                {
                    if (msg.Contains("Executed DbCommand")) counter++;
                }, LogLevel.Information)
                .Options;

            await using var context = new SalesLabContext(options);

            // 計測開始
            var sw = Stopwatch.StartNew();
            var orders = await context.Orders
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.OrderId)
                .Take(100)
                .Include(o => o.Items)
                .ToListAsync();

            foreach (var order in orders)
            {
                await context.Entry(order).Collection(o => o.Items).LoadAsync();
            }
            sw.Stop();

            return new MethodResult
            {
                Name = "方式B（一括読み込み）",
                ElapsedMs = sw.ElapsedMilliseconds,
                QueryCount = counter,
                OrderCount = orders.Count,
                ItemCount = orders.Sum(o => o.Items.Count)
            };
        }

        public class MethodResult
        {
            public string Name { get; set; } = "";
            public long ElapsedMs { get; set; }
            public int QueryCount { get; set; }
            public int OrderCount { get; set; }
            public int ItemCount { get; set; }
        }
    }
}
