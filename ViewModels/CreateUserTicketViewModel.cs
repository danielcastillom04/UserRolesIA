using System.ComponentModel.DataAnnotations;

namespace UserRolesIA.ViewModels;

public class CreateUserTicketViewModel
{
    [Required, StringLength(255)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;
}
