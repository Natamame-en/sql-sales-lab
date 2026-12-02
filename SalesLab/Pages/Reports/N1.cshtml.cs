using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalesLab.Data;
using SalesLab.Models;
using System.Diagnostics;
using Dapper;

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
            // 初期表示時はなにもしない
        }
        public async Task OnPostAsync()
        {
            Results.Clear();
            Results.Add(await AsyncLoad());
            Results.Add(await AsyncLoadWithInclude());
            Results.Add(await AsyncLoadWithDapper());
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

        // 方式C(生SQL)
        private async Task<MethodResult> AsyncLoadWithDapper()
        {
            var sql = """
                SELECT o.order_id, o.customer_id, o.order_date, o.status, o.total_amount,
                    i.item_id, i.order_id, i.product_id, i.quantity, i.unit_price
                FROM orders o
                LEFT JOIN order_items i ON i.order_id = o.order_id
                WHERE o.order_id IN (
                    SELECT order_id FROM orders
                    ORDER BY order_date DESC, order_id DESC
                    LIMIT 100)
                ORDER BY o.order_date DESC, o.order_id DESC, i.item_id
                """;

            var lookup = new Dictionary<int, Order>();
            var cs = _config.GetConnectionString("Default");
            await using var conn = new NpgsqlConnection(cs);

            var sw = Stopwatch.StartNew();
            var orders = (await conn.QueryAsync<Order, OrderItem, Order>(
                sql,
                (order, item) =>
                {
                    if (!lookup.TryGetValue(order.OrderId, out var o))
                    {
                        o = order;
                        o.Items = new List<OrderItem>();
                        lookup.Add(o.OrderId, o);
                    }
                    if (item != null && item.ItemId != 0)
                    {
                        o.Items.Add(item);
                    }
                    return o;
                },
                splitOn: "item_id")).Distinct().ToList();
            sw.Stop();

            return new MethodResult
            {
                Name = "方式C（生SQL）",
                ElapsedMs = sw.ElapsedMilliseconds,
                QueryCount = 1, // 生SQlを送信しているので1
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
