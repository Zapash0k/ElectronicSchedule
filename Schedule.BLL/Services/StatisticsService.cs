using Schedule.BLL.DTO;
using Schedule.BLL.Exceptions;
using Schedule.BLL.Services.Interfaces;
using Schedule.DAL.Entities;
using Schedule.DAL.Repositories.Interfaces;

namespace Schedule.BLL.Services;

public class StatisticsService : IStatisticsService
{
    private readonly IUnitOfWork _uow;

    public StatisticsService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<StatisticsDTO> GetOverallAsync()
    {
        var lessons = await _uow.Lessons.GetAllAsync();
        var disciplines = await _uow.Disciplines.GetAllAsync();

        return BuildStatistics(lessons, disciplines);
    }

    public async Task<StatisticsDTO> GetByDepartmentAsync(int departmentId)
    {
        _ = await _uow.Departments.GetByIdAsync(departmentId)
            ?? throw new NotFoundException(nameof(Department), departmentId);

        var teachers = await _uow.Teachers.GetByDepartmentAsync(departmentId);
        var teacherIds = teachers.Select(t => t.Id).ToHashSet();

        var allLessons = await _uow.Lessons.GetAllAsync();
        var lessons = allLessons.Where(l => teacherIds.Contains(l.TeacherId));

        var disciplines = await _uow.Disciplines.GetAllAsync();

        return BuildStatistics(lessons, disciplines);
    }

    public async Task<StatisticsDTO> GetTeacherLoadAsync(int teacherId)
    {
        _ = await _uow.Teachers.GetByIdAsync(teacherId)
            ?? throw new NotFoundException(nameof(Teacher), teacherId);

        var lessons = await _uow.Lessons.GetByTeacherAsync(teacherId);
        var disciplines = await _uow.Disciplines.GetAllAsync();

        return BuildStatistics(lessons, disciplines);
    }

    public async Task<StatisticsDTO> GetGroupLoadAsync(int groupId)
    {
        _ = await _uow.Groups.GetByIdAsync(groupId)
            ?? throw new NotFoundException(nameof(Group), groupId);

        var lessons = await _uow.Lessons.GetByGroupAsync(groupId);
        var disciplines = await _uow.Disciplines.GetAllAsync();

        return BuildStatistics(lessons, disciplines);
    }

    public async Task<StatisticsDTO> GetByDisciplineAsync(int disciplineId)
    {
        var discipline = await _uow.Disciplines.GetByIdAsync(disciplineId)
            ?? throw new NotFoundException(nameof(Discipline), disciplineId);

        var allLessons = await _uow.Lessons.GetAllAsync();
        var lessons = allLessons.Where(l => l.DisciplineId == disciplineId);

        return new StatisticsDTO
        {
            TotalLessons = lessons.Count(),
            SubjectName = discipline.Name,
            LessonsByDay = lessons
                .GroupBy(l => l.DayOfWeek)
                .ToDictionary(g => g.Key.ToString(), g => g.Count()),
            LessonsByDiscipline = new Dictionary<string, int>
            {
                { discipline.Name, lessons.Count() }
            }
        };
    }

    public async Task<(DayOfWeek Day, int LessonCount)> GetBusiestDayAsync()
    {
        var lessons = await _uow.Lessons.GetAllAsync();

        var busiest = lessons
            .GroupBy(l => l.DayOfWeek)
            .OrderByDescending(g => g.Count())
            .FirstOrDefault();

        if (busiest == null)
            return (DayOfWeek.Monday, 0);

        return (busiest.Key, busiest.Count());
    }

    private static StatisticsDTO BuildStatistics(
        IEnumerable<Lesson> lessons,
        IEnumerable<Discipline> disciplines)
    {
        var disciplineLookup = disciplines.ToDictionary(d => d.Id, d => d.Name);

        return new StatisticsDTO
        {
            TotalLessons = lessons.Count(),
            LessonsByDay = lessons
                .GroupBy(l => l.DayOfWeek)
                .ToDictionary(g => g.Key.ToString(), g => g.Count()),
            LessonsByDiscipline = lessons
                .GroupBy(l => l.DisciplineId)
                .ToDictionary(
                    g => disciplineLookup.GetValueOrDefault(g.Key, "Невідома дисципліна"),
                    g => g.Count())
        };
    }
}
