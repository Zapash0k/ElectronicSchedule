namespace Schedule.BLL.DTO;

public class RegisterDTO
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public UserRole Role { get; set; }

    // Student
    public int? GroupId { get; set; }

    // Teacher
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Patronymic { get; set; }
    public int? DepartmentId { get; set; }
}