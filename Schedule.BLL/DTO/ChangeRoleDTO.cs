namespace Schedule.BLL.DTO;

public class ChangeRoleDTO
{
    public UserRole Role { get; set; }

    // Student
    public int? GroupId { get; set; }

    // Teacher
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Patronymic { get; set; }
    public int? DepartmentId { get; set; }
}
