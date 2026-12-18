using System.ComponentModel.DataAnnotations;
using RestoManager.Models.Enums;

namespace RestoManager.Models.ViewModels;

public class CheckoutForm
{
    public OrderType OrderType { get; set; } = OrderType.DineIn;

    [MaxLength(100)]
    public string? CustomerName { get; set; }

    public int? RestaurantTableId { get; set; }

    [MaxLength(30)]
    public string? PromoCode { get; set; }

    public string PaymentChoice { get; set; } = "Later";

    public decimal Tendered { get; set; }

    public decimal CashPart { get; set; }

    public decimal CardPart { get; set; }

    public List<CheckoutLine> Lines { get; set; } = new();
}

public class CheckoutLine
{
    public int DishId { get; set; }

    public int Quantity { get; set; }

    [MaxLength(250)]
    public string? Notes { get; set; }
}

public class CollectForm
{
    public int OrderId { get; set; }

    public string PaymentChoice { get; set; } = "Cash";

    public decimal Amount { get; set; }

    public decimal Tendered { get; set; }

    public decimal CashPart { get; set; }

    public decimal CardPart { get; set; }
}

public class PosPageViewModel
{
    public List<PosCategoryViewModel> Categories { get; set; } = new();
    public List<PosDishViewModel> Dishes { get; set; } = new();
    public List<PosTableViewModel> Tables { get; set; } = new();
    public List<PosPromoViewModel> Promos { get; set; } = new();
    public decimal VatRate { get; set; }
    public string? Error { get; set; }
    public CheckoutForm Form { get; set; } = new();
}

public class PosCategoryViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int AvailableStock { get; set; }
}

public class PosDishViewModel
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public bool CanOrder { get; set; }
    public string? ImageUrl { get; set; }
}

public class PosTableViewModel
{
    public int Id { get; set; }
    public int Number { get; set; }
    public int Capacity { get; set; }
    public bool IsOccupied { get; set; }
    public bool IsReserved { get; set; }
}

public class PosPromoViewModel
{
    public string Code { get; set; } = string.Empty;
    public decimal Percent { get; set; }
}

public class KitchenBoardViewModel
{
    public List<KitchenOrderViewModel> ToPrepare { get; set; } = new();
    public List<KitchenOrderViewModel> Preparing { get; set; } = new();
    public List<KitchenOrderViewModel> Ready { get; set; } = new();
    public int AutoReadySeconds { get; set; }
    public int DelayMinutes { get; set; }
}

public class KitchenOrderViewModel
{
    public int Id { get; set; }
    public string TableName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public DateTime? ReadyAt { get; set; }
    public bool IsPaused { get; set; }
    public bool IsDelayed { get; set; }
    public int RemainingSeconds { get; set; }
    public List<KitchenItemViewModel> Items { get; set; } = new();
}

public class KitchenItemViewModel
{
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string? Notes { get; set; }
}

public class InvoiceListViewModel
{
    public List<InvoiceRowViewModel> Invoices { get; set; } = new();
    public string? Search { get; set; }
    public string Status { get; set; } = "Toutes";
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int AllCount { get; set; }
    public int UnpaidCount { get; set; }
    public int PartialCount { get; set; }
    public int PaidCount { get; set; }
}

public class InvoiceRowViewModel
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public decimal SubTotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public string PaymentLabel { get; set; } = string.Empty;
    public string StatusLabel { get; set; } = string.Empty;
    public string StatusCss { get; set; } = string.Empty;
    public int ArticleCount { get; set; }
}

public class InvoiceDetailsViewModel
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public int OrderId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public string OrderType { get; set; } = string.Empty;
    public decimal SubTotal { get; set; }
    public decimal Discount { get; set; }
    public decimal TaxRate { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public decimal Paid { get; set; }
    public decimal Remaining { get; set; }
    public string? PromoCode { get; set; }
    public string PaymentLabel { get; set; } = string.Empty;
    public string StatusLabel { get; set; } = string.Empty;
    public string StatusCss { get; set; } = string.Empty;
    public List<InvoiceLineViewModel> Lines { get; set; } = new();
    public List<InvoicePaymentViewModel> Payments { get; set; } = new();
}

public class InvoiceLineViewModel
{
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal SubTotal { get; set; }
    public string? Notes { get; set; }
}

public class InvoicePaymentViewModel
{
    public DateTime Date { get; set; }
    public string Method { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal? Tendered { get; set; }
    public decimal Change { get; set; }
}

public class PaymentsPageViewModel
{
    public List<PendingPaymentViewModel> Pending { get; set; } = new();
    public List<PaymentHistoryViewModel> History { get; set; } = new();
    public int? SelectedOrderId { get; set; }
    public decimal SelectedRemaining { get; set; }
    public string? Error { get; set; }
}

public class PendingPaymentViewModel
{
    public int OrderId { get; set; }
    public int InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public decimal Paid { get; set; }
    public decimal Remaining { get; set; }
    public string StatusLabel { get; set; } = string.Empty;
    public string StatusCss { get; set; } = string.Empty;
}

public class PaymentHistoryViewModel
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal Change { get; set; }
}

public class StatisticsPageViewModel
{
    public int OrderCount { get; set; }
    public int PreparingCount { get; set; }
    public int ServedCount { get; set; }
    public decimal Revenue { get; set; }
    public decimal RevenueToday { get; set; }
    public List<TopDishViewModel> TopDishes { get; set; } = new();
    public List<string> DayLabels { get; set; } = new();
    public List<decimal> DayTotals { get; set; } = new();
    public List<string> MonthLabels { get; set; } = new();
    public List<decimal> MonthTotals { get; set; } = new();
    public List<CategorySaleViewModel> CategorySales { get; set; } = new();
}

public class CategorySaleViewModel
{
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Amount { get; set; }
}

public class TopDishViewModel
{
    public int Rank { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Amount { get; set; }
}
