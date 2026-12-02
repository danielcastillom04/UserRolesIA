using System.ComponentModel.DataAnnotations;

namespace UserRolesIA.DTOs.Tickets;

public class CreateTicketRequest
{
    [Required, StringLength(255)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    public string? StatusId { get; set; }
    public int? PriorityId { get; set; }
    public DateTime? DueDate { get; set; }
}
