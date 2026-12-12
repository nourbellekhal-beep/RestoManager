using Microsoft.EntityFrameworkCore;
using RestoManager.Data;
using RestoManager.Models;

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

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        return await query
            .OrderBy(t => t.TableNumber)
            .ToListAsync();
    }

    public async Task<(int Total, int Available, int Occupied, int Reserved)> GetCountsAsync()
    {
        var total = await _context.RestaurantTables.CountAsync();
        var available = await _context.RestaurantTables.CountAsync(t => t.Status == TableStatus.Available);
        var occupied = await _context.RestaurantTables.CountAsync(t => t.Status == TableStatus.Occupied);
        var reserved = await _context.RestaurantTables.CountAsync(t => t.Status == TableStatus.Reserved);

        return (total, available, occupied, reserved);
    }

    public async Task<RestaurantTable?> GetByIdAsync(int id)
    {
        return await _context.RestaurantTables
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);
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

        existing.TableNumber = table.TableNumber;
        existing.Capacity = table.Capacity;
        existing.Status = table.Status;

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

        if (table.Status != TableStatus.Available)
        {
            var stateLabel = table.Status == TableStatus.Occupied ? "occupée" : "réservée";
            return (false, $"Impossible de supprimer la table n°{table.TableNumber} car elle est actuellement {stateLabel}.");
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
}
