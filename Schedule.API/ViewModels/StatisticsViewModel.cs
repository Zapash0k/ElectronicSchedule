namespace Schedule.API.ViewModels;

public class StatisticsViewModel
{
    public int TotalLessons { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public Dictionary<string, int> LessonsByDay { get; set; } = new();
    public Dictionary<string, int> LessonsByDiscipline { get; set; } = new();
}