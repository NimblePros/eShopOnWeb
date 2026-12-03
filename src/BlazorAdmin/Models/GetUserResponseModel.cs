namespace BlazorAdmin.Models;

public class GetUserResponseModel
{
    public User User { get; set; }

    public GetUserResponseModel()
    {
        User = new();
    }
}
