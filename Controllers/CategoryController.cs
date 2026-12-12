using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestoManager.Models;
using RestoManager.Services;

namespace RestoManager.Controllers;

[Authorize(Roles = AppRoles.Administrateur)]
public class CategoryController : Controller
{
    private readonly CategoryService _categoryService;

    public CategoryController(CategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        ViewBag.Search = search;
        var categories = await _categoryService.GetAllAsync(search);
        return View(categories);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var category = await _categoryService.GetByIdAsync(id);
        if (category is null)
        {
            return NotFound();
        }

        return View(category);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new Category());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category category)
    {
        if (!ModelState.IsValid)
        {
            return View(category);
        }

        var (succeeded, errorMessage) = await _categoryService.CreateAsync(category);
        if (!succeeded)
        {
            ModelState.AddModelError(nameof(Category.Name), errorMessage ?? "Impossible de créer la catégorie.");
            return View(category);
        }

        TempData["SuccessMessage"] = $"La catégorie « {category.Name} » a été ajoutée avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _categoryService.GetByIdAsync(id);
        if (category is null)
        {
            return NotFound();
        }

        return View(category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Category category)
    {
        if (id != category.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(category);
        }

        var (succeeded, errorMessage) = await _categoryService.UpdateAsync(category);
        if (!succeeded)
        {
            ModelState.AddModelError(nameof(Category.Name), errorMessage ?? "Impossible de modifier la catégorie.");
            return View(category);
        }

        TempData["SuccessMessage"] = $"La catégorie « {category.Name} » a été mise à jour.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (succeeded, message) = await _categoryService.DeleteAsync(id);
        TempData[succeeded ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }
}
