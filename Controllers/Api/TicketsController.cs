using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserRolesIA.Commands;
using UserRolesIA.Data;
using UserRolesIA.DTOs.Tickets;
using UserRolesIA.Models;

namespace UserRolesIA.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class TicketsController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TicketResponse>>> GetAll()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var tickets = await dbContext.Tickets.AsNoTracking()
            .Where(ticket => ticket.CreatedById == userId)
            .OrderByDescending(ticket => ticket.CreatedAT)
            .Select(ticket => new TicketResponse
            {
                Id = ticket.Id,
                TicketNumber = ticket.TicketNumber,
                Title = ticket.Title,
                Description = ticket.Description,
                StatusId = ticket.StatusId,
                StatusName = ticket.Status == null ? null : ticket.Status.Name,
                PriorityId = ticket.PriorityId,
                PriorityName = ticket.Priority == null ? null : ticket.Priority.Name,
                CreatedAt = ticket.CreatedAT,
                DueDate = ticket.DueDate
            }).ToListAsync();
        return Ok(tickets);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TicketResponse>> GetById(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var ticket = await dbContext.Tickets.AsNoTracking()
            .Where(item => item.Id == id && item.CreatedById == userId)
            .Select(item => new TicketResponse
            {
                Id = item.Id,
                TicketNumber = item.TicketNumber,
                Title = item.Title,
                Description = item.Description,
                StatusId = item.StatusId,
                StatusName = item.Status == null ? null : item.Status.Name,
                PriorityId = item.PriorityId,
                PriorityName = item.Priority == null ? null : item.Priority.Name,
                CreatedAt = item.CreatedAT,
                DueDate = item.DueDate
            }).FirstOrDefaultAsync();
        return ticket is null ? NotFound() : Ok(ticket);
    }

    [HttpPost]
    public async Task<ActionResult<TicketResponse>> Create(CreateTicketRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        if (request.StatusId is not null && !await dbContext.TicketStatus.AnyAsync(status => status.Id == request.StatusId))
            return BadRequest(new { message = "El estado indicado no existe." });
        if (request.PriorityId is not null && !await dbContext.PriorityTicket.AnyAsync(priority => priority.Id == request.PriorityId))
            return BadRequest(new { message = "La prioridad indicada no existe." });

        var ticket = new Ticket
        {
            TicketNumber = await CreateTicketNumberAsync(),
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            StatusId = request.StatusId,
            PriorityId = request.PriorityId,
            DueDate = request.DueDate,
            CreatedById = userId,
            CreatedAT = DateTime.UtcNow
        };
        dbContext.Tickets.Add(ticket);
        await dbContext.SaveChangesAsync();

        var response = await ToResponseAsync(ticket.Id);
        return CreatedAtAction(nameof(GetById), new { id = ticket.Id }, response);
    }

    private async Task<string> CreateTicketNumberAsync()
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var ticketNumber = CommandRunner.GenerateTicketNumber("API");
            if (!await dbContext.Tickets.AnyAsync(ticket => ticket.TicketNumber == ticketNumber))
                return ticketNumber;
        }
        throw new InvalidOperationException("No se pudo generar un número de ticket único.");
    }

    private async Task<TicketResponse?> ToResponseAsync(int id) => await dbContext.Tickets.AsNoTracking()
        .Where(ticket => ticket.Id == id)
        .Select(ticket => new TicketResponse
        {
            Id = ticket.Id,
            TicketNumber = ticket.TicketNumber,
            Title = ticket.Title,
            Description = ticket.Description,
            StatusId = ticket.StatusId,
            StatusName = ticket.Status == null ? null : ticket.Status.Name,
            PriorityId = ticket.PriorityId,
            PriorityName = ticket.Priority == null ? null : ticket.Priority.Name,
            CreatedAt = ticket.CreatedAT,
            DueDate = ticket.DueDate
        }).FirstOrDefaultAsync();
}
