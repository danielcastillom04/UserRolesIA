using System.ComponentModel.DataAnnotations;

namespace UserRolesIA.ViewModels;

public class EditTicketViewModel
{
    public int Id { get; set; }

    [Required, StringLength(255)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    public string? StatusId { get; set; }
    public int? PriorityId { get; set; }
    public string? AssignedToId { get; set; }
    public DateTime? DueDate { get; set; }
}
