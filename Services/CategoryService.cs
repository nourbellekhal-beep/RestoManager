using Microsoft.EntityFrameworkCore;
using RestoManager.Data;
using RestoManager.Models;

namespace RestoManager.Services;

public class CategoryService
{
    private readonly ApplicationDbContext _context;

    public CategoryService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Category>> GetAllAsync(string? search = null)
    {
        var query = _context.Categories
            .Include(c => c.Dishes)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c =>
                c.Name.ToLower().Contains(term) ||
                (c.Description != null && c.Description.ToLower().Contains(term)));
        }

        return await query
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<Category?> GetByIdAsync(int id)
    {
        return await _context.Categories
            .Include(c => c.Dishes)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<(bool Succeeded, string? ErrorMessage)> CreateAsync(Category category)
    {
        var name = category.Name.Trim();
        var exists = await _context.Categories
            .AnyAsync(c => c.Name.ToLower() == name.ToLower());

        if (exists)
        {
            return (false, $"Une catégorie nommée « {name} » existe déjà.");
        }

        category.Name = name;
        category.Description = string.IsNullOrWhiteSpace(category.Description)
            ? null
            : category.Description.Trim();

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Succeeded, string? ErrorMessage)> UpdateAsync(Category category)
    {
        var existing = await _context.Categories.FirstOrDefaultAsync(c => c.Id == category.Id);
        if (existing is null)
        {
            return (false, "Catégorie introuvable.");
        }

        var name = category.Name.Trim();
        var duplicate = await _context.Categories
            .AnyAsync(c => c.Id != category.Id && c.Name.ToLower() == name.ToLower());

        if (duplicate)
        {
            return (false, $"Une autre catégorie nommée « {name} » existe déjà.");
        }

        existing.Name = name;
        existing.Description = string.IsNullOrWhiteSpace(category.Description)
            ? null
            : category.Description.Trim();

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Succeeded, string Message)> DeleteAsync(int id)
    {
        var category = await _context.Categories
            .Include(c => c.Dishes)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (category is null)
        {
            return (false, "Catégorie introuvable.");
        }

        if (category.Dishes.Count > 0)
        {
            return (false, $"Impossible de supprimer la catégorie « {category.Name} » car elle contient {category.Dishes.Count} plat(s).");
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();
        return (true, $"La catégorie « {category.Name} » a été supprimée avec succès.");
    }
}
