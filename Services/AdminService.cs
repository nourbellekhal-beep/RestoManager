using Microsoft.EntityFrameworkCore;
using RestoManager.Data;
using RestoManager.ViewModels;

namespace RestoManager.Services;

public class AdminService
{
    private readonly ApplicationDbContext _context;
    private readonly TableService _tableService;

    public AdminService(ApplicationDbContext context, TableService tableService)
    {
        _context = context;
        _tableService = tableService;
    }

    /// <summary>
    /// Calcule les 5 indicateurs de l'étudiante 1 depuis SQL Server via EF Core et LINQ.
    /// </summary>
    public async Task<AdminDashboardViewModel> GetDashboardStatsAsync()
    {
        var totalDishes = await _context.Dishes.CountAsync();
        var totalCategories = await _context.Categories.CountAsync();
        var (totalTables, availableTables, _, _) = await _tableService.GetCountsAsync();
        var activeUsers = await _context.Users
            .CountAsync(u => u.IsActive);

        return new AdminDashboardViewModel
        {
            TotalDishes = totalDishes,
            TotalCategories = totalCategories,
            TotalTables = totalTables,
            AvailableTables = availableTables,
            ActiveUsers = activeUsers
        };
    }
}
