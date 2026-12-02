using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using UserRolesIA.Models;
using UserRolesIA.ViewModels;

namespace UserRolesIA.Controllers;

public class AccountController(
    UserManager<Users> userManager,
    SignInManager<Users> signInManager) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        var result = await signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
            return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Home");

        ModelState.AddModelError(string.Empty, result.IsLockedOut ? "La cuenta está bloqueada temporalmente." : "Correo o contraseña incorrectos.");
        return View(model);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = new Users
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.Name,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        var result = await userManager.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            var roleResult = await userManager.AddToRoleAsync(user, "User");
            if (!roleResult.Succeeded)
            {
                await userManager.DeleteAsync(user);
                AddIdentityErrors(roleResult);
                return View(model);
            }

            await signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        AddIdentityErrors(result);
        return View(model);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult VerifyEmail() => View(new VerifyEmailViewModel());

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyEmail(VerifyEmailViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await userManager.FindByEmailAsync(model.Email);
        TempData["StatusMessage"] = user is null
            ? "Si la cuenta existe, sigue las instrucciones de recuperación proporcionadas por el administrador."
            : "La recuperación automática por correo no está configurada. Inicia sesión o contacta con un administrador.";
        return RedirectToAction(nameof(VerifyEmail));
    }

    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel
    {
        Email = User.Identity?.Name ?? string.Empty
    });

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        var currentUser = await userManager.GetUserAsync(User);
        if (currentUser is null)
            return Challenge();

        if (!string.Equals(currentUser.Email, model.Email, StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(model.Email), "Solo puedes cambiar tu propia contraseña.");

        if (!ModelState.IsValid)
            return View(model);

        var result = await userManager.ChangePasswordAsync(currentUser, model.CurrentPassword, model.NewPassword);
        if (result.Succeeded)
        {
            await signInManager.RefreshSignInAsync(currentUser);
            TempData["StatusMessage"] = "La contraseña se ha actualizado.";
            return RedirectToAction("Index", "Home");
        }

        AddIdentityErrors(result);
        return View(model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
    }
}
