namespace Schedule.API.ViewModels;

public class TokenViewModel
{
    public string Token { get; set; } = string.Empty;
    public DateTime Expiry { get; set; }
}
