
namespace RestoManager.Models.ViewModels;

public class DashboardViewModel
{
    public int NewOrders { get; set; }
    public int TotalOrders { get; set; }
    public int WaitingOrders { get; set; }
    public int ReadyOrders { get; set; }
    public int OccupiedTables { get; set; }
    public int FreeTables { get; set; }
    public decimal RevenueToday { get; set; }

    public List<DashboardOrderViewModel> Orders { get; set; } = new();
    public List<DashboardPaymentViewModel> Payments { get; set; } = new();
    public List<PopularDishViewModel> PopularDishes { get; set; } = new();
    public List<OutOfStockViewModel> OutOfStock { get; set; } = new();
}

public class DashboardOrderViewModel
{
    public int Id { get; set; }
    public string TableCode { get; set; } = "";
    public string Customer { get; set; } = "";
    public int Articles { get; set; }
    public string Status { get; set; } = "";
    public string StatusDescription { get; set; } = "";
}

public class DashboardPaymentViewModel
{
    public int Id { get; set; }
    public string TableCode { get; set; } = "";
    public string Customer { get; set; } = "";
    public decimal Amount { get; set; }
    public string Status { get; set; } = "";
}

public class PopularDishViewModel
{
    public int Rank { get; set; }
    public string Name { get; set; } = "";
    public int OrdersCount { get; set; }
    public string Image { get; set; } = "";
}

public class OutOfStockViewModel
{
    public string Name { get; set; } = "";
    public string Availability { get; set; } = "";
}
