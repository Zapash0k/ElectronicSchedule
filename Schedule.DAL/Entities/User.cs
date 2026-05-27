namespace Schedule.DAL.Entities;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }

    public int? GroupId { get; set; }
    public Group? Group { get; set; }

    public Teacher? Teacher { get; set; }
}