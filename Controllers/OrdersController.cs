using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RestoManager.Data;
using RestoManager.Models;
using RestoManager.Models.Enums;
using RestoManager.Models.ViewModels;
using RestoManager.Options;
using RestoManager.Services;

namespace RestoManager.Controllers;

public class OrdersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly SalesService _sales;
    private readonly RestaurantOptions _options;

    public OrdersController(
        ApplicationDbContext db,
        SalesService sales,
        IOptions<RestaurantOptions> options)
    {
        _db = db;
        _sales = sales;
        _options = options.Value;
    }

    public async Task<IActionResult> Index(int? tableId, string filter = "Toutes", string search = "")
    {
        ViewData["Title"] = "Commandes";
        ViewData["Subtitle"] = "Tables, statuts et encaissement";
        ViewData["LiveRefresh"] = true;

        var orders = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Table)
            .Include(o => o.User)
            .Include(o => o.Details).ThenInclude(d => d.Dish)
            .Include(o => o.Invoice).ThenInclude(i => i!.Payments)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

        var tables = await _db.RestaurantTables
            .AsNoTracking()
            .OrderBy(t => t.TableNumber)
            .ToListAsync();

        bool IsPaid(Order o) => o.Invoice != null && o.Invoice.Status == InvoiceStatus.Paid;

        bool IsActive(Order o) =>
            o.Status is OrderStatus.New or OrderStatus.Preparing or OrderStatus.Ready;

        decimal AmountOf(Order o) =>
            o.Invoice?.FinalAmount ?? o.Details.Sum(d => d.Quantity * d.UnitPrice);

        var tableCards = tables.Select(t =>
        {
            var tableOrders = orders.Where(o => o.RestaurantTableId == t.Id).ToList();
            var activeOrders = tableOrders.Where(IsActive).ToList();
            var unpaidOrders = tableOrders
                .Where(o => !IsPaid(o) && o.Status != OrderStatus.Cancelled)
                .ToList();

            return new TableCardViewModel
            {
                Id = t.Id,
                TableName = "Table " + t.TableNumber,
                Capacity = t.Capacity,
                OrderCount = tableOrders.Count,
                CustomerCount = activeOrders.Count,
                TotalAmount = tableOrders
                    .Where(o => o.Status != OrderStatus.Cancelled)
                    .Sum(AmountOf),
                FirstOrderDate = activeOrders.Select(o => (DateTime?)o.OrderDate).Min(),
                IsOccupied = activeOrders.Any(),
                HasUnpaidOrder = unpaidOrders.Any(),
                PaymentStatus = unpaidOrders.Any() ? "Non payé" : "Payé"
            };
        }).ToList();

        var scoped = tableId.HasValue
            ? orders.Where(o => o.RestaurantTableId == tableId).ToList()
            : orders;

        IEnumerable<Order> query = scoped;
        switch (filter)
        {
            case "En cours":
                query = query.Where(o => o.Status is OrderStatus.New or OrderStatus.Preparing);
                break;
            case "Prêtes":
                query = query.Where(o => o.Status == OrderStatus.Ready);
                break;
            case "Non payées":
                query = query.Where(o => !IsPaid(o) && o.Status != OrderStatus.Cancelled);
                break;
            case "Payées":
                query = query.Where(IsPaid);
                break;
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(o =>
                o.Id.ToString().Contains(term) ||
                (o.CustomerName != null && o.CustomerName.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                (o.User != null && o.User.FullName.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                (o.Table != null && o.Table.TableNumber.ToString().Contains(term)));
        }

        var orderCards = query.Select(o => new OrderCardViewModel
        {
            Id = o.Id,
            OrderDate = o.OrderDate,
            TableName = o.Table == null ? Labels.Type(o.OrderType) : "Table " + o.Table.TableNumber,
            CustomerName = string.IsNullOrWhiteSpace(o.CustomerName)
                ? (o.User?.FullName ?? "Client")
                : o.CustomerName,
            Status = o.Status.ToString(),
            Total = AmountOf(o),
            IsPaid = IsPaid(o),
            InvoiceId = o.Invoice?.Id,
            Items = o.Details.Select(d => new OrderItemCardViewModel
            {
                DishName = d.Dish?.Name ?? "Article",
                Quantity = d.Quantity,
                UnitPrice = d.UnitPrice
            }).ToList()
        }).ToList();

        var vm = new OrdersPageViewModel
        {
            Tables = tableCards,
            Orders = orderCards,
            TotalTables = tables.Count,
            OccupiedTables = tableCards.Count(t => t.IsOccupied),
            ActiveOrders = scoped.Count(IsActive),
            TotalAmount = scoped.Where(o => o.Status != OrderStatus.Cancelled).Sum(AmountOf),
            AllCount = scoped.Count(o => o.Status != OrderStatus.Cancelled),
            InProgressCount = scoped.Count(o => o.Status is OrderStatus.New or OrderStatus.Preparing),
            ReadyCount = scoped.Count(o => o.Status == OrderStatus.Ready),
            UnpaidCount = scoped.Count(o => !IsPaid(o) && o.Status != OrderStatus.Cancelled),
            PaidCount = scoped.Count(IsPaid),
            SelectedTableId = tableId,
            Filter = filter,
            Search = search
        };

        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        ViewData["Title"] = "Détail commande";
        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Table)
            .Include(o => o.User)
            .Include(o => o.Details).ThenInclude(d => d.Dish)
            .Include(o => o.Invoice)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
            return NotFound();

        return View(order);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewData["Title"] = "Caisse";
        ViewData["Subtitle"] = "Prise de commande et ticket";
        return View(await BuildPosAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CheckoutForm form)
    {
        var result = await _sales.CheckoutAsync(form);
        if (!result.Success)
        {
            var vm = await BuildPosAsync();
            vm.Error = result.Message;
            vm.Form = form;
            ViewData["Title"] = "Caisse";
            return View(vm);
        }

        TempData["Message"] = result.Message;
        return RedirectToAction("Details", "Invoices", new { id = result.InvoiceId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus status)
    {
        var action = status switch
        {
            OrderStatus.Ready => "ready",
            OrderStatus.Served => "served",
            _ => ""
        };

        var result = await _sales.ApplyKitchenAsync(id, action);
        if (!result.Success)
            TempData["Error"] = result.Message;
        else
            TempData["Message"] = result.Message;

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Encaisser(int id)
    {
        return RedirectToAction("Index", "Payments", new { orderId = id });
    }

    private async Task<PosPageViewModel> BuildPosAsync()
    {
        var dishes = await _db.Dishes
            .AsNoTracking()
            .Include(d => d.Category)
            .OrderBy(d => d.CategoryId)
            .ThenBy(d => d.Name)
            .ToListAsync();

        var categories = await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();

        var occupied = await _db.Orders
            .AsNoTracking()
            .Where(o => o.RestaurantTableId != null
                && (o.Status == OrderStatus.New
                    || o.Status == OrderStatus.Preparing
                    || o.Status == OrderStatus.Ready))
            .Select(o => o.RestaurantTableId!.Value)
            .Distinct()
            .ToListAsync();

        var tables = await _db.RestaurantTables
            .AsNoTracking()
            .OrderBy(t => t.TableNumber)
            .ToListAsync();

        var promos = await _db.PromoCodes
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Code)
            .ToListAsync();

        return new PosPageViewModel
        {
            VatRate = _options.VatRate,
            Categories = categories.Select(c => new PosCategoryViewModel
            {
                Id = c.Id,
                Name = c.Name,
                AvailableStock = dishes
                    .Where(d => d.CategoryId == c.Id && d.IsAvailable && d.StockQuantity > 0)
                    .Sum(d => d.StockQuantity)
            }).ToList(),
            Dishes = dishes.Select(d => new PosDishViewModel
            {
                Id = d.Id,
                CategoryId = d.CategoryId,
                Name = d.Name,
                Description = d.Description ?? string.Empty,
                Price = d.Price,
                Stock = d.StockQuantity,
                CanOrder = d.IsAvailable && d.StockQuantity > 0,
                ImageUrl = d.ImageUrl
            }).ToList(),
            Tables = tables.Select(t => new PosTableViewModel
            {
                Id = t.Id,
                Number = t.TableNumber,
                Capacity = t.Capacity,
                IsOccupied = occupied.Contains(t.Id),
                IsReserved = t.Status == TableStatus.Reserved
            }).ToList(),
            Promos = promos.Select(p => new PosPromoViewModel
            {
                Code = p.Code,
                Percent = p.Percent
            }).ToList()
        };
    }
}
