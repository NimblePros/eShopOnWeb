using System.ComponentModel.DataAnnotations;

namespace BlazorAdmin.Models;

public class CreateRoleRequestModel
{
    [Required(ErrorMessage = "The Name field is required")]
    public string Name { get; set; }
}
