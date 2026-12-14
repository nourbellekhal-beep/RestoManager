using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestoManager.Data;

namespace RestoManager.Controllers;

public class LiveController : Controller
{
    private readonly ApplicationDbContext _db;

    public LiveController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Stamp()
    {
        var orderStamp = await _db.Orders.MaxAsync(o => (DateTime?)o.UpdatedAt);
        var paymentStamp = await _db.Payments.MaxAsync(p => (DateTime?)p.PaymentDate);
        var orderCount = await _db.Orders.CountAsync();
        var paymentCount = await _db.Payments.CountAsync();
        var stock = await _db.Dishes.SumAsync(d => (int?)d.StockQuantity) ?? 0;

        return Json(new
        {
            stamp = $"{orderStamp:O}|{paymentStamp:O}|{orderCount}|{paymentCount}|{stock}"
        });
    }
}
