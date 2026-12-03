namespace BlazorAdmin.Models;

public class UpdateUserRequestModel
{
    public User User { get; set; }

    public UpdateUserRequestModel()
    {
        User = new();
    }
}
