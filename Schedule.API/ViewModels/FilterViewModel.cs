namespace Schedule.API.ViewModels;

public class FilterViewModel
{
    public int? GroupId { get; set; }
    public int? TeacherId { get; set; }
    public int? ClassroomId { get; set; }
    public int? DisciplineId { get; set; }
    public int? DepartmentId { get; set; }
    public DayOfWeek? DayOfWeek { get; set; }
    public bool? IsOddWeek { get; set; }
}