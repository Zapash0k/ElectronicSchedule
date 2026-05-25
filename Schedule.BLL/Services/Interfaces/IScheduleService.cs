using Schedule.BLL.DTO;

namespace Schedule.BLL.Services.Interfaces;

public interface IScheduleService
{
    // Lessons
    Task<IEnumerable<LessonDTO>> GetScheduleAsync(FilterDTO filter);
    Task<IEnumerable<LessonDTO>> GetByGroupAsync(int groupId);
    Task<IEnumerable<LessonDTO>> GetByTeacherAsync(int teacherId);
    Task<LessonDTO> GetByIdAsync(int id);
    Task<LessonDTO> AddLessonAsync(CreateLessonDTO dto);
    Task<LessonDTO> UpdateLessonAsync(int id, CreateLessonDTO dto);
    Task DeleteLessonAsync(int id);

    // Reference data
    Task<IEnumerable<TeacherDTO>> GetAllTeachersAsync();
    Task<IEnumerable<GroupDTO>> GetAllGroupsAsync();
    Task<GroupDTO> AddGroupAsync(CreateGroupDTO dto);
    Task<IEnumerable<ClassroomDTO>> GetAllClassroomsAsync();
    Task<ClassroomDTO> AddClassroomAsync(CreateClassroomDTO dto);
    Task<IEnumerable<DisciplineDTO>> GetAllDisciplinesAsync();
    Task<DisciplineDTO> AddDisciplineAsync(CreateDisciplineDTO dto);
    Task<IEnumerable<DepartmentDTO>> GetAllDepartmentsAsync();
    Task<DepartmentDTO> AddDepartmentAsync(CreateDepartmentDTO dto);
}
