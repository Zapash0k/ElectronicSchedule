using Schedule.BLL.DTO;

namespace Schedule.BLL.Services.Interfaces;

public interface IStatisticsService
{
    Task<StatisticsDTO> GetOverallAsync();
    Task<IEnumerable<NamedStatisticsDTO>> GetAllDepartmentsAsync();
    Task<IEnumerable<NamedStatisticsDTO>> GetAllTeachersAsync();
    Task<IEnumerable<NamedStatisticsDTO>> GetAllGroupsAsync();
    Task<IEnumerable<NamedStatisticsDTO>> GetAllDisciplinesAsync();
    Task<(DayOfWeek Day, int LessonCount)> GetBusiestDayAsync();
}