namespace Schedule.BLL.DTO;

public class UserDTO
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }

    // Student info
    public int? GroupId { get; set; }
    public string? GroupName { get; set; }

    // Teacher info
    public int? TeacherId { get; set; }
    public string? TeacherFullName { get; set; }
    public string? DepartmentName { get; set; }
}