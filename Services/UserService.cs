using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RestoManager.Data;
using RestoManager.Models;
using RestoManager.ViewModels;

namespace RestoManager.Services;

public class UserService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<User> _userManager;

    public UserService(ApplicationDbContext context, UserManager<User> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<UserIndexViewModel> GetUsersAsync(string? search, string? role, bool? isActive)
    {
        var query = _context.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                (u.Email != null && u.Email.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(role) && AppRoles.All.Contains(role))
        {
            query = query.Where(u => u.Role == role);
        }

        if (isActive.HasValue)
        {
            query = query.Where(u => u.IsActive == isActive.Value);
        }

        var users = await query
            .OrderBy(u => u.FullName)
            .ToListAsync();

        var totalCount = await _context.Users.CountAsync();
        var activeCount = await _context.Users.CountAsync(u => u.IsActive);

        return new UserIndexViewModel
        {
            Users = users,
            SearchTerm = search,
            SelectedRole = role,
            SelectedStatus = isActive,
            TotalCount = totalCount,
            ActiveCount = activeCount
        };
    }

    public async Task<User?> GetByIdAsync(string id)
    {
        return await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<(bool Succeeded, string? ErrorMessage)> CreateUserAsync(UserViewModel model)
    {
        if (!AppRoles.All.Contains(model.Role))
        {
            return (false, "Le rôle sélectionné est invalide.");
        }

        if (string.IsNullOrWhiteSpace(model.Password))
        {
            return (false, "Le mot de passe est obligatoire lors de la création.");
        }

        var normalizedEmail = model.Email.Trim();
        var existingUser = await _userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser is not null)
        {
            return (false, "Un compte existe déjà avec cette adresse e-mail.");
        }

        var user = new User
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            EmailConfirmed = true,
            FullName = model.FullName.Trim(),
            Role = model.Role,
            IsActive = model.IsActive
        };

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join(" ", createResult.Errors.Select(e => e.Description));
            return (false, errors);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, model.Role);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            var errors = string.Join(" ", roleResult.Errors.Select(e => e.Description));
            return (false, errors);
        }

        return (true, null);
    }

    public async Task<(bool Succeeded, string? ErrorMessage)> UpdateUserAsync(UserViewModel model, string? currentUserId)
    {
        if (string.IsNullOrWhiteSpace(model.Id))
        {
            return (false, "Identifiant utilisateur manquant.");
        }

        if (!AppRoles.All.Contains(model.Role))
        {
            return (false, "Le rôle sélectionné est invalide.");
        }

        var user = await _userManager.FindByIdAsync(model.Id);
        if (user is null)
        {
            return (false, "Utilisateur introuvable.");
        }

        if (user.Id == currentUserId && !model.IsActive)
        {
            return (false, "Vous ne pouvez pas désactiver votre propre compte connecté.");
        }

        var normalizedEmail = model.Email.Trim();
        if (!string.Equals(user.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase))
        {
            var existingByEmail = await _userManager.FindByEmailAsync(normalizedEmail);
            if (existingByEmail is not null && existingByEmail.Id != user.Id)
            {
                return (false, "Cette adresse e-mail est déjà utilisée par un autre compte.");
            }

            user.Email = normalizedEmail;
            user.UserName = normalizedEmail;
        }

        user.FullName = model.FullName.Trim();
        user.Role = model.Role;
        user.IsActive = model.IsActive;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return (false, string.Join(" ", updateResult.Errors.Select(e => e.Description)));
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (!currentRoles.Contains(model.Role) || currentRoles.Count > 1)
        {
            if (currentRoles.Count > 0)
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
            }

            await _userManager.AddToRoleAsync(user, model.Role);
        }

        if (!string.IsNullOrWhiteSpace(model.Password))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var passwordResult = await _userManager.ResetPasswordAsync(user, token, model.Password);
            if (!passwordResult.Succeeded)
            {
                return (false, string.Join(" ", passwordResult.Errors.Select(e => e.Description)));
            }
        }

        if (!user.IsActive)
        {
            await _userManager.UpdateSecurityStampAsync(user);
        }

        return (true, null);
    }

    public async Task<(bool Succeeded, bool NewStatus, string Message)> ToggleActiveStatusAsync(string id, string? currentUserId)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return (false, false, "Utilisateur introuvable.");
        }

        if (user.Id == currentUserId && user.IsActive)
        {
            return (false, user.IsActive, "Vous ne pouvez pas désactiver votre propre compte connecté.");
        }

        user.IsActive = !user.IsActive;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return (false, !user.IsActive, "Erreur lors de la mise à jour du statut du compte.");
        }

        if (!user.IsActive)
        {
            await _userManager.UpdateSecurityStampAsync(user);
        }

        var message = user.IsActive
            ? $"Le compte de {user.FullName} a été réactivé."
            : $"Le compte de {user.FullName} a été désactivé.";

        return (true, user.IsActive, message);
    }
}
