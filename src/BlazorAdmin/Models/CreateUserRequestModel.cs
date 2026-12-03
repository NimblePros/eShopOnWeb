namespace BlazorAdmin.Models;

public class CreateUserRequestModel
{
    public User User { get; set; }

    public CreateUserRequestModel()
    {
        User = new();
    }
}
