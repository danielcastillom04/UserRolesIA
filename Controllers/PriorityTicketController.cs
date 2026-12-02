using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserRolesIA.Data;
using UserRolesIA.Models;

namespace UserRolesIA.Controllers;

[Authorize(Roles = "Admin")]
public class PriorityTicketController(AppDbContext dbContext) : Controller
{
    public async Task<IActionResult> Index() => View(await dbContext.PriorityTicket.AsNoTracking().OrderBy(item => item.Name).ToListAsync());

    [HttpGet]
    public IActionResult Create() => View(new PriorityTicket());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PriorityTicket priority)
    {
        if (!ModelState.IsValid)
            return View(priority);
        priority.CreatedAt = priority.UpdatedAt = DateTime.UtcNow;
        dbContext.PriorityTicket.Add(priority);
        try
        {
            await dbContext.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(priority.Name), "Ya existe una prioridad con ese nombre.");
            return View(priority);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var priority = await dbContext.PriorityTicket.FindAsync(id);
        return priority is null ? NotFound() : View(priority);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name")] PriorityTicket input)
    {
        if (id != input.Id)
            return BadRequest();
        if (!ModelState.IsValid)
            return View(input);

        var priority = await dbContext.PriorityTicket.FindAsync(id);
        if (priority is null)
            return NotFound();
        priority.Name = input.Name.Trim();
        priority.UpdatedAt = DateTime.UtcNow;
        try
        {
            await dbContext.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(input.Name), "Ya existe una prioridad con ese nombre.");
            return View(input);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var priority = await dbContext.PriorityTicket.FindAsync(id);
        if (priority is null)
            return NotFound();
        dbContext.PriorityTicket.Remove(priority);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] = "No se puede eliminar una prioridad que está siendo utilizada por tickets.";
        }
        return RedirectToAction(nameof(Index));
    }
}
