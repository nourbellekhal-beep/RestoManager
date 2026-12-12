using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RestoManager.Models;
using RestoManager.Services;
using RestoManager.ViewModels;

namespace RestoManager.Controllers;

[Authorize(Roles = AppRoles.Administrateur)]
public class UserController : Controller
{
    private readonly UserService _userService;
    private readonly UserManager<User> _userManager;

    public UserController(UserService userService, UserManager<User> userManager)
    {
        _userService = userService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? role, bool? isActive)
    {
        var viewModel = await _userService.GetUsersAsync(search, role, isActive);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        var user = await _userService.GetByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        return View(user);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new UserViewModel { IsActive = true, Role = AppRoles.Serveur });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Le mot de passe est obligatoire.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (succeeded, errorMessage) = await _userService.CreateUserAsync(model);
        if (!succeeded)
        {
            ModelState.AddModelError(string.Empty, errorMessage ?? "Impossible de créer l'utilisateur.");
            return View(model);
        }

        TempData["SuccessMessage"] = $"L'utilisateur « {model.FullName} » a été créé avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        var user = await _userService.GetByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var viewModel = new UserViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Role = user.Role,
            IsActive = user.IsActive
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UserViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.Remove(nameof(model.Password));
            ModelState.Remove(nameof(model.ConfirmPassword));
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var currentUserId = _userManager.GetUserId(User);
        var (succeeded, errorMessage) = await _userService.UpdateUserAsync(model, currentUserId);
        if (!succeeded)
        {
            ModelState.AddModelError(string.Empty, errorMessage ?? "Impossible de modifier l'utilisateur.");
            return View(model);
        }

        TempData["SuccessMessage"] = $"Le compte de « {model.FullName} » a été mis à jour.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(string id)
    {
        var currentUserId = _userManager.GetUserId(User);
        var (succeeded, _, message) = await _userService.ToggleActiveStatusAsync(id, currentUserId);

        TempData[succeeded ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }
}
