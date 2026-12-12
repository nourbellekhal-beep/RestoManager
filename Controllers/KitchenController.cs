using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RestoManager.Data;
using RestoManager.Models.Enums;
using RestoManager.Models.ViewModels;
using RestoManager.Options;
using RestoManager.Services;

namespace RestoManager.Controllers;

public class KitchenController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly SalesService _sales;
    private readonly RestaurantOptions _options;

    public KitchenController(
        ApplicationDbContext db,
        SalesService sales,
        IOptions<RestaurantOptions> options)
    {
        _db = db;
        _sales = sales;
        _options = options.Value;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Cuisine";
        ViewData["Subtitle"] = "Préparation des commandes";
        ViewData["LiveRefresh"] = true;
        return View(await BuildAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Act(int id, string action)
    {
        var result = await _sales.ApplyKitchenAsync(id, action);
        if (!result.Success)
            TempData["Error"] = result.Message;
        else
            TempData["Message"] = result.Message;

        return RedirectToAction(nameof(Index));
    }

    private async Task<KitchenBoardViewModel> BuildAsync()
    {
        var orders = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Table)
            .Include(o => o.Details).ThenInclude(d => d.Dish)
            .Where(o => o.Status == OrderStatus.New
                || o.Status == OrderStatus.Preparing
                || o.Status == OrderStatus.Ready)
            .OrderBy(o => o.OrderDate)
            .ToListAsync();

        KitchenOrderViewModel Map(Models.Order o) => new()
        {
            Id = o.Id,
            TableName = o.Table == null ? Labels.Type(o.OrderType) : "Table " + o.Table.TableNumber,
            CustomerName = string.IsNullOrWhiteSpace(o.CustomerName) ? "Client" : o.CustomerName,
            OrderDate = o.OrderDate,
            ReadyAt = o.ReadyAt,
            IsPaused = o.IsPaused,
            IsDelayed = o.IsDelayed,
            RemainingSeconds = o.RemainingSeconds,
            Items = o.Details.Select(d => new KitchenItemViewModel
            {
                Name = d.Dish?.Name ?? "Article",
                Quantity = d.Quantity,
                Notes = d.Notes
            }).ToList()
        };

        return new KitchenBoardViewModel
        {
            AutoReadySeconds = _options.AutoReadySeconds,
            DelayMinutes = _options.DelayMinutes,
            ToPrepare = orders
                .Where(o => o.Status == OrderStatus.New || (o.Status == OrderStatus.Preparing && o.IsPaused))
                .Select(Map)
                .ToList(),
            Preparing = orders
                .Where(o => o.Status == OrderStatus.Preparing && !o.IsPaused)
                .Select(Map)
                .ToList(),
            Ready = orders
                .Where(o => o.Status == OrderStatus.Ready)
                .Select(Map)
                .ToList()
        };
    }
}
