namespace Schedule.API.ViewModels;

public class TeacherViewModel
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Patronymic { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
}