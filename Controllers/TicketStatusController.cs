using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserRolesIA.Data;
using UserRolesIA.Models;

namespace UserRolesIA.Controllers;

[Authorize(Roles = "Admin")]
public class TicketStatusController(AppDbContext dbContext) : Controller
{
    public async Task<IActionResult> Index() => View(await dbContext.TicketStatus.AsNoTracking().OrderBy(item => item.Name).ToListAsync());

    [HttpGet]
    public IActionResult Create() => View(new TicketStatus());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TicketStatus status)
    {
        if (!ModelState.IsValid)
            return View(status);
        status.Id = Guid.NewGuid().ToString();
        status.CreatedAt = status.UpdatedAt = DateTime.UtcNow;
        dbContext.TicketStatus.Add(status);
        try
        {
            await dbContext.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(status.Name), "Ya existe un estado con ese nombre.");
            return View(status);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var status = await dbContext.TicketStatus.FindAsync(id);
        return status is null ? NotFound() : View(status);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, [Bind("Id,Name")] TicketStatus input)
    {
        if (id != input.Id)
            return BadRequest();
        if (!ModelState.IsValid)
            return View(input);

        var status = await dbContext.TicketStatus.FindAsync(id);
        if (status is null)
            return NotFound();
        status.Name = input.Name.Trim();
        status.UpdatedAt = DateTime.UtcNow;
        try
        {
            await dbContext.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(input.Name), "Ya existe un estado con ese nombre.");
            return View(input);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var status = await dbContext.TicketStatus.FindAsync(id);
        if (status is null)
            return NotFound();
        dbContext.TicketStatus.Remove(status);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] = "No se puede eliminar un estado que está siendo utilizado por tickets.";
        }
        return RedirectToAction(nameof(Index));
    }
}
