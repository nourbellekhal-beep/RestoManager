using Microsoft.EntityFrameworkCore;
using RestoManager.Data;
using RestoManager.Models.Enums;

namespace RestoManager.Services;

public class OrderLifecycleService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OrderLifecycleService> _logger;

    public OrderLifecycleService(
        IServiceScopeFactory scopeFactory,
        ILogger<OrderLifecycleService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PromoteReadyOrdersAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Le passage automatique en cuisine a échoué.");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    private async Task PromoteReadyOrdersAsync(CancellationToken stoppingToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var now = DateTime.Now;

        var due = await db.Orders
            .Where(o => o.Status == OrderStatus.Preparing
                && !o.IsPaused
                && o.ReadyAt != null
                && o.ReadyAt <= now)
            .ToListAsync(stoppingToken);

        if (due.Count == 0)
            return;

        foreach (var order in due)
        {
            order.Status = OrderStatus.Ready;
            order.IsPaused = false;
            order.UpdatedAt = now;
        }

        await db.SaveChangesAsync(stoppingToken);
    }
}
