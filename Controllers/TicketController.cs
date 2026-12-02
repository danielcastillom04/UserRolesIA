using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using UserRolesIA.Commands;
using UserRolesIA.Data;
using UserRolesIA.Models;
using UserRolesIA.ViewModels;

namespace UserRolesIA.Controllers;

[Authorize(Roles = "Admin,User")]
public class TicketController(AppDbContext dbContext, UserManager<Users> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var query = TicketQuery();
        if (!User.IsInRole("Admin"))
        {
            var userId = userManager.GetUserId(User);
            query = query.Where(ticket => ticket.CreatedById == userId);
        }
        return View(await query.OrderByDescending(ticket => ticket.CreatedAT).ToListAsync());
    }

    [Authorize(Roles = "User")]
    public async Task<IActionResult> MyTickets()
    {
        var userId = userManager.GetUserId(User);
        var tickets = await TicketQuery().Where(ticket => ticket.CreatedById == userId)
            .OrderByDescending(ticket => ticket.CreatedAT).ToListAsync();
        return View(tickets);
    }

    [Authorize(Roles = "User")]
    [HttpGet]
    public IActionResult CreateUserTicket() => View(new CreateUserTicketViewModel());

    [Authorize(Roles = "User")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUserTicket(CreateUserTicketViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var userId = userManager.GetUserId(User);
        var ticket = new Ticket
        {
            TicketNumber = await CreateTicketNumberAsync("MVC"),
            Title = model.Title.Trim(),
            Description = model.Description.Trim(),
            CreatedById = userId,
            CreatedAT = DateTime.UtcNow
        };
        dbContext.Tickets.Add(ticket);
        await dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(MyTickets));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateTicketListsAsync();
        return View(new Ticket());
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("TicketNumber,Title,Description,StatusId,PriorityId,AssignedToId,DueDate")] Ticket ticket)
    {
        if (!ModelState.IsValid)
        {
            await PopulateTicketListsAsync(ticket.StatusId, ticket.PriorityId, ticket.AssignedToId);
            return View(ticket);
        }

        ticket.TicketNumber = string.IsNullOrWhiteSpace(ticket.TicketNumber)
            ? await CreateTicketNumberAsync("MVC")
            : ticket.TicketNumber.Trim();
        ticket.CreatedById = userManager.GetUserId(User);
        ticket.CreatedAT = DateTime.UtcNow;
        dbContext.Tickets.Add(ticket);
        try
        {
            await dbContext.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(ticket.TicketNumber), "El número de ticket ya existe o las referencias seleccionadas no son válidas.");
            await PopulateTicketListsAsync(ticket.StatusId, ticket.PriorityId, ticket.AssignedToId);
            return View(ticket);
        }
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var ticket = await dbContext.Tickets.FindAsync(id);
        if (ticket is null)
            return NotFound();
        await PopulateTicketListsAsync(ticket.StatusId, ticket.PriorityId, ticket.AssignedToId);
        return View(new EditTicketViewModel
        {
            Id = ticket.Id,
            Title = ticket.Title,
            Description = ticket.Description,
            StatusId = ticket.StatusId,
            PriorityId = ticket.PriorityId,
            AssignedToId = ticket.AssignedToId,
            DueDate = ticket.DueDate
        });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditTicketViewModel input)
    {
        if (id != input.Id)
            return BadRequest();
        if (!ModelState.IsValid)
        {
            await PopulateTicketListsAsync(input.StatusId, input.PriorityId, input.AssignedToId);
            return View(input);
        }

        var ticket = await dbContext.Tickets.FindAsync(id);
        if (ticket is null)
            return NotFound();

        ticket.Title = input.Title.Trim();
        ticket.Description = input.Description.Trim();
        ticket.StatusId = input.StatusId;
        ticket.PriorityId = input.PriorityId;
        ticket.AssignedToId = input.AssignedToId;
        ticket.DueDate = input.DueDate;
        ticket.UpdateAT = DateTime.UtcNow;
        await dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ticket = await TicketQuery().FirstOrDefaultAsync(item => item.Id == id);
        if (ticket is null || (!User.IsInRole("Admin") && ticket.CreatedById != userManager.GetUserId(User)))
            return NotFound();
        return View(ticket);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var ticket = await TicketQuery().FirstOrDefaultAsync(item => item.Id == id);
        return ticket is null ? NotFound() : View(ticket);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var ticket = await dbContext.Tickets.FindAsync(id);
        if (ticket is null)
            return NotFound();
        dbContext.Tickets.Remove(ticket);
        await dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private IQueryable<Ticket> TicketQuery() => dbContext.Tickets.AsNoTracking()
        .Include(ticket => ticket.Status)
        .Include(ticket => ticket.Priority)
        .Include(ticket => ticket.AssignedTo)
        .Include(ticket => ticket.CreatedBy)
        .Include(ticket => ticket.ResolvedBy)
        .Include(ticket => ticket.ClosedBy);

    private async Task PopulateTicketListsAsync(string? statusId = null, int? priorityId = null, string? assignedToId = null)
    {
        ViewBag.StatusId = new SelectList(await dbContext.TicketStatus.AsNoTracking().OrderBy(item => item.Name).ToListAsync(), "Id", "Name", statusId);
        ViewBag.PriorityId = new SelectList(await dbContext.PriorityTicket.AsNoTracking().OrderBy(item => item.Name).ToListAsync(), "Id", "Name", priorityId);
        ViewBag.AssignedToId = new SelectList(await userManager.Users.AsNoTracking().OrderBy(item => item.FullName).ToListAsync(), "Id", "FullName", assignedToId);
    }

    private async Task<string> CreateTicketNumberAsync(string source)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var ticketNumber = CommandRunner.GenerateTicketNumber(source);
            if (!await dbContext.Tickets.AnyAsync(ticket => ticket.TicketNumber == ticketNumber))
                return ticketNumber;
        }
        throw new InvalidOperationException("No se pudo generar un número de ticket único.");
    }
}
