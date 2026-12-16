using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using RestoManager.Data;
using RestoManager.Models;

namespace RestoManager.Services;

public class DishService
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp", ".gif"];
    private const long MaxImageSizeBytes = 5 * 1024 * 1024; // 5 Mo

    private readonly ApplicationDbContext _context;

    public DishService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Dish>> GetDishesAsync(
        string? search = null,
        int? categoryId = null,
        bool? isAvailable = null,
        string? sortBy = "name_asc")
    {
        var query = _context.Dishes
            .Include(d => d.Category)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(d => d.Name.ToLower().Contains(term));
        }

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(d => d.CategoryId == categoryId.Value);
        }

        if (isAvailable.HasValue)
        {
            query = query.Where(d => d.IsAvailable == isAvailable.Value);
        }

        query = sortBy switch
        {
            "price_asc" => query.OrderBy(d => d.Price).ThenBy(d => d.Name),
            "price_desc" => query.OrderByDescending(d => d.Price).ThenBy(d => d.Name),
            "name_desc" => query.OrderByDescending(d => d.Name),
            _ => query.OrderBy(d => d.Name)
        };

        return await query.ToListAsync();
    }

    /// <summary>
    /// Retourne uniquement les plats disponibles pouvant être proposés pour une nouvelle commande.
    /// </summary>
    public async Task<IReadOnlyList<Dish>> GetAvailableDishesForOrderAsync(
        int? categoryId = null,
        string? search = null)
    {
        return await GetDishesAsync(
            search: search,
            categoryId: categoryId,
            isAvailable: true,
            sortBy: "name_asc");
    }

    public async Task<Dish?> GetByIdAsync(int id)
    {
        return await _context.Dishes
            .Include(d => d.Category)
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id);
    }

    public async Task<IReadOnlyList<Category>> GetCategoriesForSelectAsync()
    {
        return await _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<(bool Succeeded, string? ErrorMessage)> CreateAsync(
        Dish dish,
        IFormFile? imageFile,
        string webRootPath)
    {
        var validationError = await ValidateDishAsync(dish);
        if (validationError is not null)
        {
            return (false, validationError);
        }

        if (imageFile is not null && imageFile.Length > 0)
        {
            var (savedUrl, imgError) = await SaveImageAsync(imageFile, webRootPath);
            if (imgError is not null)
            {
                return (false, imgError);
            }

            dish.ImageUrl = savedUrl;
        }
        else
        {
            dish.ImageUrl = dish.ImageUrl?.Trim();
            var imageError = ValidateLocalImageUrl(dish.ImageUrl, webRootPath);
            if (imageError is not null)
            {
                return (false, imageError);
            }
        }

        dish.Name = dish.Name.Trim();
        dish.Description = string.IsNullOrWhiteSpace(dish.Description) ? null : dish.Description.Trim();

        _context.Dishes.Add(dish);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Succeeded, string? ErrorMessage)> UpdateAsync(
        Dish dish,
        IFormFile? imageFile,
        string webRootPath)
    {
        var existing = await _context.Dishes.FirstOrDefaultAsync(d => d.Id == dish.Id);
        if (existing is null)
        {
            return (false, "Plat introuvable.");
        }

        var validationError = await ValidateDishAsync(dish);
        if (validationError is not null)
        {
            return (false, validationError);
        }

        if (imageFile is not null && imageFile.Length > 0)
        {
            var (savedUrl, imgError) = await SaveImageAsync(imageFile, webRootPath);
            if (imgError is not null)
            {
                return (false, imgError);
            }

            existing.ImageUrl = savedUrl;
        }
        else
        {
            var imageUrl = dish.ImageUrl?.Trim();
            var imageError = ValidateLocalImageUrl(imageUrl, webRootPath);
            if (imageError is not null)
            {
                return (false, imageError);
            }

            if (!string.IsNullOrWhiteSpace(imageUrl))
            {
                existing.ImageUrl = imageUrl;
            }
        }

        existing.Name = dish.Name.Trim();
        existing.Description = string.IsNullOrWhiteSpace(dish.Description) ? null : dish.Description.Trim();
        existing.Price = dish.Price;
        existing.IsAvailable = dish.IsAvailable;
        existing.CategoryId = dish.CategoryId;

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Succeeded, string Message)> ToggleAvailabilityAsync(int id)
    {
        var dish = await _context.Dishes.FirstOrDefaultAsync(d => d.Id == id);
        if (dish is null)
        {
            return (false, "Plat introuvable.");
        }

        dish.IsAvailable = !dish.IsAvailable;
        await _context.SaveChangesAsync();

        var message = dish.IsAvailable
            ? $"Le plat « {dish.Name} » est maintenant disponible."
            : $"Le plat « {dish.Name} » a été désactivé (indisponible pour les nouvelles commandes).";

        return (true, message);
    }

    private async Task<string?> ValidateDishAsync(Dish dish)
    {
        if (string.IsNullOrWhiteSpace(dish.Name))
        {
            return "Le nom du plat est obligatoire.";
        }

        if (dish.Price <= 0)
        {
            return "Le prix doit être strictement supérieur à zéro.";
        }

        var categoryExists = await _context.Categories.AnyAsync(c => c.Id == dish.CategoryId);
        if (!categoryExists)
        {
            return "Une catégorie valide doit être sélectionnée.";
        }

        return null;
    }

    private static string? ValidateLocalImageUrl(string? imageUrl, string webRootPath)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return null;
        }

        if (!imageUrl.StartsWith("/images/", StringComparison.OrdinalIgnoreCase) ||
            imageUrl.Contains('\\') ||
            imageUrl.Contains('?') ||
            imageUrl.Contains('#'))
        {
            return "L'image doit être un fichier local du projet ou être téléversée.";
        }

        var imagesRoot = Path.GetFullPath(Path.Combine(webRootPath, "images"));
        var imagePath = Path.GetFullPath(Path.Combine(
            webRootPath,
            imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
        var relativePath = Path.GetRelativePath(imagesRoot, imagePath);
        if (relativePath == ".." ||
            relativePath.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
            Path.IsPathRooted(relativePath) ||
            !File.Exists(imagePath))
        {
            return "Le fichier image local est introuvable dans /images/.";
        }

        return null;
    }

    private static async Task<(string? ImageUrl, string? ErrorMessage)> SaveImageAsync(IFormFile file, string webRootPath)
    {
        if (file.Length > MaxImageSizeBytes)
        {
            return (null, "L'image ne doit pas dépasser 5 Mo.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return (null, "Format d'image non supporté. Utilisez JPG, PNG, WEBP ou GIF.");
        }

        var folder = Path.Combine(webRootPath, "images", "dishes");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return ($"/images/dishes/{fileName}", null);
    }
}
