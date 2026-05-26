namespace Schedule.BLL.DTO;

public class NamedStatisticsDTO
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int TotalLessons { get; set; }
    public Dictionary<string, int> LessonsByDay { get; set; } = new();
}