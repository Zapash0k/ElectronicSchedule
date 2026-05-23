using Schedule.BLL.DTO;

namespace Schedule.BLL.Services.Interfaces;

public interface IStatisticsService
{
    Task<StatisticsDTO> GetOverallAsync();
    Task<StatisticsDTO> GetByDepartmentAsync(int departmentId);
    Task<StatisticsDTO> GetTeacherLoadAsync(int teacherId);
    Task<StatisticsDTO> GetGroupLoadAsync(int groupId);
    Task<StatisticsDTO> GetByDisciplineAsync(int disciplineId);
    Task<(DayOfWeek Day, int LessonCount)> GetBusiestDayAsync();
}
