using Dapper;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalesLab.Data;

// Dapperの列名とプロパティ名のマッピングを、スネークケースとキャメルケースで一致させる
DefaultTypeMap.MatchNamesWithUnderscores = true;

var builder = WebApplication.CreateBuilder(args);
// Add services to the container.
builder.Services.AddRazorPages();

builder.Services.AddDbContext<SalesLabContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default"))
           .LogTo(Console.WriteLine, Microsoft.Extensions.Logging.LogLevel.Information));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
