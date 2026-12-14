using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestoManager.Data;
using RestoManager.Models.Enums;
using RestoManager.Models.ViewModels;
using RestoManager.Services;

namespace RestoManager.Controllers;

public class PaymentsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly SalesService _sales;

    public PaymentsController(ApplicationDbContext db, SalesService sales)
    {
        _db = db;
        _sales = sales;
    }

    public async Task<IActionResult> Index(int? orderId)
    {
        ViewData["Title"] = "Paiements";
        ViewData["Subtitle"] = "Encaissements et historique";
        ViewData["LiveRefresh"] = true;

        var pendingInvoices = await _db.Invoices
            .AsNoTracking()
            .Include(i => i.Payments)
            .Include(i => i.Order)!.ThenInclude(o => o!.Table)
            .Where(i => i.Status != InvoiceStatus.Paid && i.Order!.Status != OrderStatus.Cancelled)
            .OrderBy(i => i.InvoiceDate)
            .ToListAsync();

        var pending = pendingInvoices.Select(i =>
        {
            var paid = i.Payments.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.Amount);
            return new PendingPaymentViewModel
            {
                OrderId = i.OrderId,
                InvoiceId = i.Id,
                InvoiceNumber = i.InvoiceNumber,
                TableName = i.Order?.Table == null
                    ? Labels.Type(i.Order!.OrderType)
                    : "Table " + i.Order.Table.TableNumber,
                CustomerName = string.IsNullOrWhiteSpace(i.Order?.CustomerName) ? "Client" : i.Order!.CustomerName!,
                Total = i.FinalAmount,
                Paid = paid,
                Remaining = i.FinalAmount - paid,
                StatusLabel = Labels.Invoice(i.Status),
                StatusCss = Labels.InvoiceCss(i.Status)
            };
        }).ToList();

        var history = await _db.Payments
            .AsNoTracking()
            .Include(p => p.Invoice)!.ThenInclude(i => i!.Order)!.ThenInclude(o => o!.Table)
            .OrderByDescending(p => p.PaymentDate)
            .Take(40)
            .ToListAsync();

        var selected = pending.FirstOrDefault(p => p.OrderId == orderId) ?? pending.FirstOrDefault();

        var vm = new PaymentsPageViewModel
        {
            Pending = pending,
            SelectedOrderId = selected?.OrderId,
            SelectedRemaining = selected?.Remaining ?? 0,
            History = history.Select(p => new PaymentHistoryViewModel
            {
                Id = p.Id,
                Date = p.PaymentDate,
                InvoiceNumber = p.Invoice?.InvoiceNumber ?? "—",
                TableName = p.Invoice?.Order?.Table == null
                    ? "—"
                    : "Table " + p.Invoice!.Order!.Table!.TableNumber,
                CustomerName = string.IsNullOrWhiteSpace(p.Invoice?.Order?.CustomerName)
                    ? "Client"
                    : p.Invoice!.Order!.CustomerName!,
                Method = Labels.Pay(p.Method),
                Amount = p.Amount,
                Change = p.TenderedAmount.HasValue ? Math.Max(0, p.TenderedAmount.Value - p.Amount) : 0
            }).ToList()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Collect(CollectForm form)
    {
        var result = await _sales.CollectAsync(form);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction(nameof(Index), new { orderId = form.OrderId });
        }

        TempData["Message"] = result.Message;
        if (result.InvoiceId.HasValue)
            return RedirectToAction("Details", "Invoices", new { id = result.InvoiceId });

        return RedirectToAction(nameof(Index));
    }
}
