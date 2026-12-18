using Microsoft.EntityFrameworkCore;
using RestoManager.Data;
using RestoManager.Models;
using RestoManager.Models.Enums;

namespace RestoManager.Services;

public class TableService
{
    private readonly ApplicationDbContext _context;

    public TableService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<RestaurantTable>> GetTablesAsync(
        string? search = null,
        TableStatus? status = null)
    {
        var query = _context.RestaurantTables
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            if (int.TryParse(term, out var number))
            {
                query = query.Where(t => t.TableNumber == number || t.Capacity == number);
            }
            else
            {
                query = query.Where(t => t.TableNumber.ToString().Contains(term));
            }
        }

        var tables = await query
            .OrderBy(t => t.TableNumber)
            .ToListAsync();

        if (tables.Count == 0)
        {
            return tables;
        }

        var occupiedTableIds = await GetOccupiedTableIdsAsync(tables.Select(t => t.Id).ToArray());
        foreach (var table in tables)
        {
            table.Status = ResolveStatus(table.Status, occupiedTableIds.Contains(table.Id));
        }

        return status.HasValue
            ? tables.Where(t => t.Status == status.Value).ToList()
            : tables;
    }

    public async Task<(int Total, int Available, int Occupied, int Reserved)> GetCountsAsync()
    {
        var tables = await GetTablesAsync();
        var total = tables.Count;
        var available = tables.Count(t => t.Status == TableStatus.Available);
        var occupied = tables.Count(t => t.Status == TableStatus.Occupied);
        var reserved = tables.Count(t => t.Status == TableStatus.Reserved);

        return (total, available, occupied, reserved);
    }

    public async Task<RestaurantTable?> GetByIdAsync(int id)
    {
        var table = await _context.RestaurantTables
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);

        if (table is not null)
        {
            table.Status = ResolveStatus(table.Status, await HasActiveOrdersAsync(id));
        }

        return table;
    }

    public async Task<(bool Succeeded, string? ErrorMessage)> CreateAsync(RestaurantTable table)
    {
        if (table.TableNumber <= 0)
        {
            return (false, "Le numéro de table doit être supérieur à zéro.");
        }

        if (table.Capacity < 1 || table.Capacity > 50)
        {
            return (false, "La capacité doit être comprise entre 1 et 50 personnes.");
        }

        if (!Enum.IsDefined(typeof(TableStatus), table.Status) || table.Status == TableStatus.Occupied)
        {
            return (false, "Le statut occupé est calculé automatiquement à partir des commandes actives.");
        }

        var exists = await _context.RestaurantTables
            .AnyAsync(t => t.TableNumber == table.TableNumber);

        if (exists)
        {
            return (false, $"La table n°{table.TableNumber} existe déjà.");
        }

        _context.RestaurantTables.Add(table);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Succeeded, string? ErrorMessage)> UpdateAsync(RestaurantTable table)
    {
        var existing = await _context.RestaurantTables.FirstOrDefaultAsync(t => t.Id == table.Id);
        if (existing is null)
        {
            return (false, "Table introuvable.");
        }

        if (table.TableNumber <= 0)
        {
            return (false, "Le numéro de table doit être supérieur à zéro.");
        }

        if (table.Capacity < 1 || table.Capacity > 50)
        {
            return (false, "La capacité doit être comprise entre 1 et 50 personnes.");
        }

        var duplicate = await _context.RestaurantTables
            .AnyAsync(t => t.Id != table.Id && t.TableNumber == table.TableNumber);

        if (duplicate)
        {
            return (false, $"Une autre table porte déjà le numéro {table.TableNumber}.");
        }

        var hasActiveOrders = await HasActiveOrdersAsync(existing.Id);
        if (!Enum.IsDefined(typeof(TableStatus), table.Status)
            || (!hasActiveOrders && table.Status == TableStatus.Occupied))
        {
            return (false, "Le statut occupé est calculé automatiquement à partir des commandes actives.");
        }

        existing.TableNumber = table.TableNumber;
        existing.Capacity = table.Capacity;
        if (!hasActiveOrders)
        {
            existing.Status = table.Status;
        }

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Succeeded, string Message)> DeleteAsync(int id)
    {
        var table = await _context.RestaurantTables.FirstOrDefaultAsync(t => t.Id == id);
        if (table is null)
        {
            return (false, "Table introuvable.");
        }

        if (await HasActiveOrdersAsync(table.Id))
        {
            return (false, $"Impossible de supprimer la table n°{table.TableNumber} car elle est actuellement occupée par une commande active.");
        }

        if (table.Status == TableStatus.Reserved)
        {
            return (false, $"Impossible de supprimer la table n°{table.TableNumber} car elle est actuellement réservée.");
        }

        try
        {
            _context.RestaurantTables.Remove(table);
            await _context.SaveChangesAsync();
            return (true, $"La table n°{table.TableNumber} a été supprimée avec succès.");
        }
        catch (DbUpdateException)
        {
            return (false, $"Impossible de supprimer la table n°{table.TableNumber} car elle est liée à des commandes ou réservations existantes.");
        }
    }

    private async Task<HashSet<int>> GetOccupiedTableIdsAsync(IReadOnlyCollection<int> tableIds)
    {
        return (await _context.Orders
            .AsNoTracking()
            .Where(o => o.RestaurantTableId.HasValue
                && tableIds.Contains(o.RestaurantTableId.Value)
                && (o.Status == OrderStatus.New
                    || o.Status == OrderStatus.Preparing
                    || o.Status == OrderStatus.Ready))
            .Select(o => o.RestaurantTableId!.Value)
            .Distinct()
            .ToListAsync())
            .ToHashSet();
    }

    private Task<bool> HasActiveOrdersAsync(int tableId)
    {
        return _context.Orders
            .AsNoTracking()
            .AnyAsync(o => o.RestaurantTableId == tableId
                && (o.Status == OrderStatus.New
                    || o.Status == OrderStatus.Preparing
                    || o.Status == OrderStatus.Ready));
    }

    private static TableStatus ResolveStatus(TableStatus savedStatus, bool hasActiveOrders)
    {
        if (hasActiveOrders)
        {
            return TableStatus.Occupied;
        }

        return savedStatus == TableStatus.Reserved
            ? TableStatus.Reserved
            : TableStatus.Available;
    }
}
