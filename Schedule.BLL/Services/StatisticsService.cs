using Schedule.BLL.DTO;
using Schedule.BLL.Exceptions;
using Schedule.BLL.Services.Interfaces;
using Schedule.DAL.Repositories.Interfaces;

namespace Schedule.BLL.Services;

public class StatisticsService : IStatisticsService
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserContext _currentUser;

    public StatisticsService(IUnitOfWork uow, ICurrentUserContext currentUser)
    {
        _uow = uow;
        _currentUser = currentUser;
    }

    private void RequireRole(params UserRole[] roles)
    {
        if (!_currentUser.IsAuthenticated)
            throw new UnauthorizedException();
        if (!roles.Contains(_currentUser.CurrentUser!.Role))
            throw new ForbiddenException();
    }

    public async Task<StatisticsDTO> GetOverallAsync()
    {
        RequireRole(UserRole.Administrator, UserRole.ManagementStaff);
        var lessons = await _uow.Lessons.GetAllAsync();
        var disciplines = await _uow.Disciplines.GetAllAsync();
        return BuildStatistics(lessons, disciplines);
    }

    public async Task<IEnumerable<NamedStatisticsDTO>> GetAllDepartmentsAsync()
    {
        RequireRole(UserRole.Administrator, UserRole.ManagementStaff);
        var departments = await _uow.Departments.GetAllAsync();
        var teachers = await _uow.Teachers.GetAllAsync();
        var allLessons = await _uow.Lessons.GetAllAsync();
        var lessonsList = allLessons.ToList();

        var result = new List<NamedStatisticsDTO>();
        foreach (var dept in departments)
        {
            var teacherIds = teachers
                .Where(t => t.DepartmentId == dept.Id)
                .Select(t => t.Id)
                .ToHashSet();

            var lessons = lessonsList.Where(l => teacherIds.Contains(l.TeacherId)).ToList();

            result.Add(new NamedStatisticsDTO
            {
                Id = dept.Id,
                Name = dept.Name,
                TotalLessons = lessons.Count,
                LessonsByDay = lessons
                    .GroupBy(l => l.DayOfWeek)
                    .ToDictionary(g => g.Key.ToString(), g => g.Count())
            });
        }
        return result;
    }

    public async Task<IEnumerable<NamedStatisticsDTO>> GetAllTeachersAsync()
    {
        RequireRole(UserRole.Administrator, UserRole.ManagementStaff);
        var teachers = await _uow.Teachers.GetAllAsync();
        var allLessons = await _uow.Lessons.GetAllAsync();
        var lessonsList = allLessons.ToList();

        var result = new List<NamedStatisticsDTO>();
        foreach (var teacher in teachers)
        {
            var lessons = lessonsList.Where(l => l.TeacherId == teacher.Id).ToList();
            result.Add(new NamedStatisticsDTO
            {
                Id = teacher.Id,
                Name = $"{teacher.LastName} {teacher.FirstName}" +
                       (teacher.Patronymic != null ? $" {teacher.Patronymic}" : ""),
                TotalLessons = lessons.Count,
                LessonsByDay = lessons
                    .GroupBy(l => l.DayOfWeek)
                    .ToDictionary(g => g.Key.ToString(), g => g.Count())
            });
        }
        return result;
    }

    public async Task<IEnumerable<NamedStatisticsDTO>> GetAllGroupsAsync()
    {
        RequireRole(UserRole.Administrator, UserRole.ManagementStaff);
        var groups = await _uow.Groups.GetAllAsync();
        var allLessons = await _uow.Lessons.GetAllAsync();
        var lessonsList = allLessons.ToList();

        var result = new List<NamedStatisticsDTO>();
        foreach (var group in groups)
        {
            var lessons = lessonsList.Where(l => l.GroupId == group.Id).ToList();
            result.Add(new NamedStatisticsDTO
            {
                Id = group.Id,
                Name = group.Name,
                TotalLessons = lessons.Count,
                LessonsByDay = lessons
                    .GroupBy(l => l.DayOfWeek)
                    .ToDictionary(g => g.Key.ToString(), g => g.Count())
            });
        }
        return result;
    }

    public async Task<IEnumerable<NamedStatisticsDTO>> GetAllDisciplinesAsync()
    {
        RequireRole(UserRole.Administrator, UserRole.ManagementStaff);
        var disciplines = await _uow.Disciplines.GetAllAsync();
        var allLessons = await _uow.Lessons.GetAllAsync();
        var lessonsList = allLessons.ToList();

        var result = new List<NamedStatisticsDTO>();
        foreach (var discipline in disciplines)
        {
            var lessons = lessonsList.Where(l => l.DisciplineId == discipline.Id).ToList();
            result.Add(new NamedStatisticsDTO
            {
                Id = discipline.Id,
                Name = discipline.Name,
                TotalLessons = lessons.Count,
                LessonsByDay = lessons
                    .GroupBy(l => l.DayOfWeek)
                    .ToDictionary(g => g.Key.ToString(), g => g.Count())
            });
        }
        return result;
    }

    public async Task<(DayOfWeek Day, int LessonCount)> GetBusiestDayAsync()
    {
        RequireRole(UserRole.Administrator, UserRole.ManagementStaff);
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
        IEnumerable<Schedule.DAL.Entities.Lesson> lessons,
        IEnumerable<Schedule.DAL.Entities.Discipline> disciplines)
    {
        var disciplineLookup = disciplines.ToDictionary(d => d.Id, d => d.Name);
        var lessonsList = lessons.ToList();

        return new StatisticsDTO
        {
            TotalLessons = lessonsList.Count,
            LessonsByDay = lessonsList
                .GroupBy(l => l.DayOfWeek)
                .ToDictionary(g => g.Key.ToString(), g => g.Count()),
            LessonsByDiscipline = lessonsList
                .GroupBy(l => l.DisciplineId)
                .ToDictionary(
                    g => disciplineLookup.GetValueOrDefault(g.Key, "Невідома дисципліна"),
                    g => g.Count())
        };
    }
}