
using RestoManager.Models.Enums;

namespace RestoManager.Models.ViewModels
{
    public class OrdersPageViewModel
    {
        public List<TableCardViewModel> Tables { get; set; } = new();

        public List<OrderCardViewModel> Orders { get; set; } = new();

        public int TotalTables { get; set; }
        public int OccupiedTables { get; set; }
        public int ActiveOrders { get; set; }
        public decimal TotalAmount { get; set; }

        public int AllCount { get; set; }
        public int InProgressCount { get; set; }
        public int ReadyCount { get; set; }
        public int UnpaidCount { get; set; }
        public int PaidCount { get; set; }

        public int? SelectedTableId { get; set; }
        public string Filter { get; set; } = "Toutes";
        public string Search { get; set; } = "";
    }

    public class TableCardViewModel
    {
        public int Id { get; set; }
        public string TableName { get; set; } = "";

        public int Capacity { get; set; }
        public int CustomerCount { get; set; }

        public int OrderCount { get; set; }

        public decimal TotalAmount { get; set; }

        public DateTime? FirstOrderDate { get; set; }

        public bool IsOccupied { get; set; }
        public bool HasUnpaidOrder { get; set; }

        public string PaymentStatus { get; set; } = "Payé";
    }

    public class OrderCardViewModel
    {
        public int Id { get; set; }

        public DateTime OrderDate { get; set; }

        public string TableName { get; set; } = "";
        public string CustomerName { get; set; } = "";

        public string Status { get; set; } = "";

        public decimal Total { get; set; }

        public bool IsPaid { get; set; }
        public int? InvoiceId { get; set; }

        public List<OrderItemCardViewModel> Items { get; set; } = new();
    }

    public class OrderItemCardViewModel
    {
        public string DishName { get; set; } = "";
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }

        public decimal SubTotal => Quantity * UnitPrice;
    }
}
