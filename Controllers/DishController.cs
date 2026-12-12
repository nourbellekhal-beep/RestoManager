using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestoManager.Models;
using RestoManager.Services;
using RestoManager.ViewModels;

namespace RestoManager.Controllers;

[Authorize]
public class DishController : Controller
{
    private readonly DishService _dishService;
    private readonly IWebHostEnvironment _environment;

    public DishController(DishService dishService, IWebHostEnvironment environment)
    {
        _dishService = dishService;
        _environment = environment;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        int? categoryId,
        bool? isAvailable,
        string? sortBy = "name_asc")
    {
        var dishes = await _dishService.GetDishesAsync(search, categoryId, isAvailable, sortBy);
        var categories = await _dishService.GetCategoriesForSelectAsync();

        var viewModel = new DishIndexViewModel
        {
            Dishes = dishes,
            Categories = categories,
            SearchTerm = search,
            SelectedCategoryId = categoryId,
            SelectedAvailability = isAvailable,
            SortBy = sortBy ?? "name_asc"
        };

        return View(viewModel);
    }

    /// <summary>
    /// Menu des plats disponibles uniquement pour la prise de commande (Étudiante 2 / Serveur).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> AvailableMenu(int? categoryId, string? search)
    {
        var dishes = await _dishService.GetAvailableDishesForOrderAsync(categoryId, search);
        var categories = await _dishService.GetCategoriesForSelectAsync();

        var viewModel = new DishIndexViewModel
        {
            Dishes = dishes,
            Categories = categories,
            SearchTerm = search,
            SelectedCategoryId = categoryId,
            SelectedAvailability = true,
            SortBy = "name_asc"
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> AvailableForOrder(int? categoryId, string? search)
    {
        var dishes = await _dishService.GetAvailableDishesForOrderAsync(categoryId, search);
        var result = dishes.Select(d => new
        {
            d.Id,
            d.Name,
            d.Description,
            d.Price,
            d.ImageUrl,
            d.CategoryId,
            CategoryName = d.Category?.Name
        });

        return Json(result);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var dish = await _dishService.GetByIdAsync(id);
        if (dish is null)
        {
            return NotFound();
        }

        return View(dish);
    }

    [Authorize(Roles = AppRoles.Administrateur)]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var categories = await _dishService.GetCategoriesForSelectAsync();
        return View(new DishFormViewModel
        {
            IsAvailable = true,
            Categories = categories
        });
    }

    [Authorize(Roles = AppRoles.Administrateur)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DishFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Categories = await _dishService.GetCategoriesForSelectAsync();
            return View(model);
        }

        var dish = new Dish
        {
            Name = model.Name,
            Description = model.Description,
            Price = model.Price,
            ImageUrl = model.ImageUrl,
            IsAvailable = model.IsAvailable,
            CategoryId = model.CategoryId
        };

        var (succeeded, errorMessage) = await _dishService.CreateAsync(dish, model.ImageFile, _environment.WebRootPath);
        if (!succeeded)
        {
            ModelState.AddModelError(string.Empty, errorMessage ?? "Impossible d'ajouter le plat.");
            model.Categories = await _dishService.GetCategoriesForSelectAsync();
            return View(model);
        }

        TempData["SuccessMessage"] = $"Le plat « {dish.Name} » a été ajouté au menu.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Administrateur)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var dish = await _dishService.GetByIdAsync(id);
        if (dish is null)
        {
            return NotFound();
        }

        var categories = await _dishService.GetCategoriesForSelectAsync();
        var model = new DishFormViewModel
        {
            Id = dish.Id,
            Name = dish.Name,
            Description = dish.Description,
            Price = dish.Price,
            ImageUrl = dish.ImageUrl,
            IsAvailable = dish.IsAvailable,
            CategoryId = dish.CategoryId,
            Categories = categories
        };

        return View(model);
    }

    [Authorize(Roles = AppRoles.Administrateur)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DishFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            model.Categories = await _dishService.GetCategoriesForSelectAsync();
            return View(model);
        }

        var dish = new Dish
        {
            Id = model.Id,
            Name = model.Name,
            Description = model.Description,
            Price = model.Price,
            ImageUrl = model.ImageUrl,
            IsAvailable = model.IsAvailable,
            CategoryId = model.CategoryId
        };

        var (succeeded, errorMessage) = await _dishService.UpdateAsync(dish, model.ImageFile, _environment.WebRootPath);
        if (!succeeded)
        {
            ModelState.AddModelError(string.Empty, errorMessage ?? "Impossible de modifier le plat.");
            model.Categories = await _dishService.GetCategoriesForSelectAsync();
            return View(model);
        }

        TempData["SuccessMessage"] = $"Le plat « {dish.Name} » a été mis à jour.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Administrateur)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleAvailability(int id)
    {
        var (succeeded, message) = await _dishService.ToggleAvailabilityAsync(id);
        TempData[succeeded ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }
}
