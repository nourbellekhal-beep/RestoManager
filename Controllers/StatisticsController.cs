using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestoManager.Data;
using RestoManager.Models.Enums;
using RestoManager.Models.ViewModels;

namespace RestoManager.Controllers;

public class StatisticsController : Controller
{
    private readonly ApplicationDbContext _db;

    public StatisticsController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Statistiques";
        ViewData["Subtitle"] = "Ventes calculées sur les paiements enregistrés";
        ViewData["LiveRefresh"] = true;

        var orders = await _db.Orders.AsNoTracking()
            .Select(o => o.Status)
            .ToListAsync();

        var payments = await _db.Payments
            .AsNoTracking()
            .Where(p => p.Status == PaymentStatus.Completed)
            .Select(p => new { p.PaymentDate, p.Amount })
            .ToListAsync();

        var today = DateTime.Today;
        var dayStart = today.AddDays(-13);
        var monthStart = new DateTime(today.Year, today.Month, 1).AddMonths(-5);

        var days = Enumerable.Range(0, 14)
            .Select(offset => dayStart.AddDays(offset))
            .Select(day => new
            {
                Label = day.ToString("dd/MM"),
                Total = payments.Where(p => p.PaymentDate.Date == day).Sum(p => p.Amount)
            })
            .ToList();

        var months = Enumerable.Range(0, 6)
            .Select(offset => monthStart.AddMonths(offset))
            .Select(month => new
            {
                Label = month.ToString("MMM yyyy"),
                Total = payments.Where(p => p.PaymentDate.Year == month.Year && p.PaymentDate.Month == month.Month).Sum(p => p.Amount)
            })
            .ToList();

        var top = await _db.OrderDetails
            .AsNoTracking()
            .Where(d => d.Order!.Status != OrderStatus.Cancelled)
            .GroupBy(d => d.Dish!.Name)
            .Select(g => new
            {
                Name = g.Key,
                Quantity = g.Sum(x => x.Quantity),
                Amount = g.Sum(x => x.Quantity * x.UnitPrice)
            })
            .OrderByDescending(x => x.Quantity)
            .Take(6)
            .ToListAsync();

        var categoryRows = await _db.OrderDetails
            .AsNoTracking()
            .Include(d => d.Order)
            .Include(d => d.Dish)!.ThenInclude(dish => dish!.Category)
            .Where(d => d.Order != null
                && d.Order.Status != OrderStatus.Cancelled
                && d.Dish != null
                && d.Dish.Category != null)
            .ToListAsync();

        var categorySales = categoryRows
            .GroupBy(d => d.Dish!.Category!.Name)
            .Select(g => new CategorySaleViewModel
            {
                Name = g.Key,
                Quantity = g.Sum(d => d.Quantity),
                Amount = g.Sum(d => d.Quantity * d.UnitPrice)
            })
            .Where(s => s.Amount > 0)
            .OrderByDescending(s => s.Amount)
            .ToList();

        var vm = new StatisticsPageViewModel
        {
            OrderCount = orders.Count(s => s != OrderStatus.Cancelled),
            PreparingCount = orders.Count(s => s == OrderStatus.Preparing),
            ServedCount = orders.Count(s => s == OrderStatus.Served),
            Revenue = payments.Sum(p => p.Amount),
            RevenueToday = payments.Where(p => p.PaymentDate >= today).Sum(p => p.Amount),
            DayLabels = days.Select(d => d.Label).ToList(),
            DayTotals = days.Select(d => d.Total).ToList(),
            MonthLabels = months.Select(m => m.Label).ToList(),
            MonthTotals = months.Select(m => m.Total).ToList(),
            CategorySales = categorySales,
            TopDishes = top.Select((d, index) => new TopDishViewModel
            {
                Rank = index + 1,
                Name = d.Name,
                Quantity = d.Quantity,
                Amount = d.Amount
            }).ToList()
        };

        return View(vm);
    }
}
