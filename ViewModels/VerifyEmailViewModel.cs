using System.ComponentModel.DataAnnotations;

namespace UserRolesIA.ViewModels;

public class VerifyEmailViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}
