using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestoManager.Models;
using RestoManager.Services;

namespace RestoManager.Controllers;

[Authorize(Roles = $"{AppRoles.Administrateur},{AppRoles.Serveur}")]
public class RestaurantTableController : Controller
{
    private readonly TableService _tableService;

    public RestaurantTableController(TableService tableService)
    {
        _tableService = tableService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, TableStatus? status)
    {
        var tables = await _tableService.GetTablesAsync(search, status);
        var (total, available, occupied, reserved) = await _tableService.GetCountsAsync();

        ViewBag.Search = search;
        ViewBag.SelectedStatus = status;
        ViewBag.TotalCount = total;
        ViewBag.AvailableCount = available;
        ViewBag.OccupiedCount = occupied;
        ViewBag.ReservedCount = reserved;

        return View(tables);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var table = await _tableService.GetByIdAsync(id);
        if (table is null)
        {
            return NotFound();
        }

        return View(table);
    }

    [Authorize(Roles = AppRoles.Administrateur)]
    [HttpGet]
    public IActionResult Create()
    {
        return View(new RestaurantTable { Capacity = 4, Status = TableStatus.Available });
    }

    [Authorize(Roles = AppRoles.Administrateur)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RestaurantTable table)
    {
        if (!ModelState.IsValid)
        {
            return View(table);
        }

        var (succeeded, errorMessage) = await _tableService.CreateAsync(table);
        if (!succeeded)
        {
            ModelState.AddModelError(nameof(RestaurantTable.TableNumber), errorMessage ?? "Impossible d'ajouter la table.");
            return View(table);
        }

        TempData["SuccessMessage"] = $"La table n°{table.TableNumber} ({table.Capacity} places) a été ajoutée au plan.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Administrateur)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var table = await _tableService.GetByIdAsync(id);
        if (table is null)
        {
            return NotFound();
        }

        return View(table);
    }

    [Authorize(Roles = AppRoles.Administrateur)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RestaurantTable table)
    {
        if (id != table.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(table);
        }

        var (succeeded, errorMessage) = await _tableService.UpdateAsync(table);
        if (!succeeded)
        {
            ModelState.AddModelError(nameof(RestaurantTable.TableNumber), errorMessage ?? "Impossible de modifier la table.");
            return View(table);
        }

        TempData["SuccessMessage"] = $"La table n°{table.TableNumber} a été mise à jour.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Administrateur)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditFromPlan(RestaurantTable table)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Données de table invalides. Vérifiez le numéro et la capacité.";
            return RedirectToAction(nameof(Index));
        }

        var (succeeded, errorMessage) = await _tableService.UpdateAsync(table);
        TempData[succeeded ? "SuccessMessage" : "ErrorMessage"] = succeeded
            ? $"La table n°{table.TableNumber} a été mise à jour ({table.Status})."
            : (errorMessage ?? "Impossible de mettre à jour la table.");

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Administrateur)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (succeeded, message) = await _tableService.DeleteAsync(id);
        TempData[succeeded ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }
}
