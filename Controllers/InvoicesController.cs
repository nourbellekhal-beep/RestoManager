using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestoManager.Data;
using RestoManager.Models.Enums;
using RestoManager.Models.ViewModels;
using RestoManager.Services;

namespace RestoManager.Controllers;

public class InvoicesController : Controller
{
    private readonly ApplicationDbContext _db;

    public InvoicesController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? search, string status = "Toutes", DateTime? from = null, DateTime? to = null)
    {
        ViewData["Title"] = "Factures";
        ViewData["Subtitle"] = "Tickets issus des commandes";
        ViewData["LiveRefresh"] = true;

        var invoices = await _db.Invoices
            .AsNoTracking()
            .Include(i => i.Payments)
            .Include(i => i.Order)!.ThenInclude(o => o!.Table)
            .Include(i => i.Order)!.ThenInclude(o => o!.Details)
            .OrderByDescending(i => i.InvoiceDate)
            .ToListAsync();

        var vm = new InvoiceListViewModel
        {
            Search = search,
            Status = status,
            From = from,
            To = to,
            AllCount = invoices.Count,
            UnpaidCount = invoices.Count(i => i.Status == InvoiceStatus.Unpaid),
            PartialCount = invoices.Count(i => i.Status == InvoiceStatus.PartiallyPaid),
            PaidCount = invoices.Count(i => i.Status == InvoiceStatus.Paid)
        };

        IEnumerable<Models.Invoice> query = invoices;
        if (from.HasValue)
            query = query.Where(i => i.InvoiceDate.Date >= from.Value.Date);
        if (to.HasValue)
            query = query.Where(i => i.InvoiceDate.Date <= to.Value.Date);

        query = status switch
        {
            "En attente" => query.Where(i => i.Status == InvoiceStatus.Unpaid),
            "Partielle" => query.Where(i => i.Status == InvoiceStatus.PartiallyPaid),
            "Payée" => query.Where(i => i.Status == InvoiceStatus.Paid),
            _ => query
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(i =>
                i.InvoiceNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (i.Order?.CustomerName != null && i.Order.CustomerName.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                (i.Order?.Table != null && ("Table " + i.Order.Table.TableNumber).Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        vm.Invoices = query.Select(MapRow).ToList();
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        ViewData["Title"] = "Facture";
        ViewData["Subtitle"] = "Aperçu imprimable";

        var invoice = await _db.Invoices
            .AsNoTracking()
            .Include(i => i.Payments)
            .Include(i => i.Order)!.ThenInclude(o => o!.Table)
            .Include(i => i.Order)!.ThenInclude(o => o!.Details)!.ThenInclude(d => d.Dish)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (invoice?.Order == null)
            return NotFound();

        var paid = invoice.Payments
            .Where(p => p.Status == PaymentStatus.Completed)
            .Sum(p => p.Amount);

        var vm = new InvoiceDetailsViewModel
        {
            Id = invoice.Id,
            Number = invoice.InvoiceNumber,
            Date = invoice.InvoiceDate,
            OrderId = invoice.OrderId,
            CustomerName = string.IsNullOrWhiteSpace(invoice.Order.CustomerName) ? "Client" : invoice.Order.CustomerName,
            TableName = invoice.Order.Table == null ? Labels.Type(invoice.Order.OrderType) : "Table " + invoice.Order.Table.TableNumber,
            OrderType = Labels.Type(invoice.Order.OrderType),
            SubTotal = invoice.TotalAmount,
            Discount = invoice.Discount,
            TaxRate = invoice.TaxRate,
            Tax = invoice.TaxAmount,
            Total = invoice.FinalAmount,
            Paid = paid,
            Remaining = invoice.FinalAmount - paid,
            PromoCode = invoice.PromoCode,
            PaymentLabel = Labels.Methods(invoice.Payments.Where(p => p.Status == PaymentStatus.Completed).Select(p => p.Method)),
            StatusLabel = Labels.Invoice(invoice.Status),
            StatusCss = Labels.InvoiceCss(invoice.Status),
            Lines = invoice.Order.Details.Select(d => new InvoiceLineViewModel
            {
                Name = d.Dish?.Name ?? "Article",
                Quantity = d.Quantity,
                UnitPrice = d.UnitPrice,
                SubTotal = d.Quantity * d.UnitPrice,
                Notes = d.Notes
            }).ToList(),
            Payments = invoice.Payments
                .OrderBy(p => p.PaymentDate)
                .Select(p => new InvoicePaymentViewModel
                {
                    Date = p.PaymentDate,
                    Method = Labels.Pay(p.Method),
                    Amount = p.Amount,
                    Tendered = p.TenderedAmount,
                    Change = p.TenderedAmount.HasValue
                        ? Math.Max(0, p.TenderedAmount.Value - p.Amount)
                        : 0
                }).ToList()
        };

        return View(vm);
    }

    private static InvoiceRowViewModel MapRow(Models.Invoice invoice)
    {
        return new InvoiceRowViewModel
        {
            Id = invoice.Id,
            Number = invoice.InvoiceNumber,
            Date = invoice.InvoiceDate,
            CustomerName = string.IsNullOrWhiteSpace(invoice.Order?.CustomerName) ? "Client" : invoice.Order!.CustomerName!,
            TableName = invoice.Order?.Table == null
                ? (invoice.Order == null ? "—" : Labels.Type(invoice.Order.OrderType))
                : "Table " + invoice.Order.Table.TableNumber,
            SubTotal = invoice.TotalAmount,
            Discount = invoice.Discount,
            Tax = invoice.TaxAmount,
            Total = invoice.FinalAmount,
            PaymentLabel = Labels.Methods(invoice.Payments.Where(p => p.Status == PaymentStatus.Completed).Select(p => p.Method)),
            StatusLabel = Labels.Invoice(invoice.Status),
            StatusCss = Labels.InvoiceCss(invoice.Status),
            ArticleCount = invoice.Order?.Details.Sum(d => d.Quantity) ?? 0
        };
    }
}
