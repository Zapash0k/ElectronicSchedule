using AutoMapper;
using Schedule.BLL.DTO;
using Schedule.BLL.Exceptions;
using Schedule.BLL.Services.Interfaces;
using Schedule.DAL.Repositories.Interfaces;
using Dal = Schedule.DAL.Entities;

namespace Schedule.BLL.Services;

public class ScheduleService : IScheduleService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly ICurrentUserContext _currentUser;

    public ScheduleService(IUnitOfWork uow, IMapper mapper, ICurrentUserContext currentUser)
    {
        _uow = uow;
        _mapper = mapper;
        _currentUser = currentUser;
    }

    private void RequireAuth() 
    {
        if (!_currentUser.IsAuthenticated)
            throw new UnauthorizedException();
    }

    private void RequireRole(params UserRole[] roles)
    {
        RequireAuth();
        if (!roles.Contains(_currentUser.CurrentUser!.Role))
            throw new ForbiddenException();
    }

    // Повертає розклад з фільтрацією — фільтруємо в памяті після GetAllAsync
    public async Task<IEnumerable<LessonDTO>> GetScheduleAsync(FilterDTO filter)
    {
        RequireRole(UserRole.Administrator, UserRole.ManagementStaff);
        var lessons = await _uow.Lessons.GetAllAsync();

        if (filter.GroupId.HasValue)
            lessons = lessons.Where(l => l.GroupId == filter.GroupId);
        if (filter.TeacherId.HasValue)
            lessons = lessons.Where(l => l.TeacherId == filter.TeacherId);
        if (filter.ClassroomId.HasValue)
            lessons = lessons.Where(l => l.ClassroomId == filter.ClassroomId);
        if (filter.DisciplineId.HasValue)
            lessons = lessons.Where(l => l.DisciplineId == filter.DisciplineId);
        if (filter.DepartmentId.HasValue)
            lessons = lessons.Where(l => l.Group.DepartmentId == filter.DepartmentId
                                      || l.Teacher.DepartmentId == filter.DepartmentId);
        if (filter.DayOfWeek.HasValue)
            lessons = lessons.Where(l => l.DayOfWeek == filter.DayOfWeek);
        if (filter.IsOddWeek.HasValue)
            lessons = lessons.Where(l => l.IsOddWeek == filter.IsOddWeek);

        return _mapper.Map<IEnumerable<LessonDTO>>(lessons);
    }

    public async Task<IEnumerable<LessonDTO>> GetByGroupAsync(int groupId)
    {
        RequireAuth();
        var lessons = await _uow.Lessons.GetByGroupAsync(groupId);
        return _mapper.Map<IEnumerable<LessonDTO>>(lessons);
    }

    public async Task<IEnumerable<LessonDTO>> GetByTeacherAsync(int teacherId)
    {
        RequireRole(UserRole.Administrator, UserRole.ManagementStaff, UserRole.Teacher);
        // Teachers can only view their own schedule
        if (_currentUser.CurrentUser!.Role == UserRole.Teacher
            && _currentUser.CurrentUser.TeacherId != teacherId)
            throw new ForbiddenException("Викладач може переглядати лише свій розклад.");
        var lessons = await _uow.Lessons.GetByTeacherAsync(teacherId);
        return _mapper.Map<IEnumerable<LessonDTO>>(lessons);
    }

    public async Task<LessonDTO> GetByIdAsync(int id)
    {
        RequireRole(UserRole.Administrator, UserRole.ManagementStaff, UserRole.Editor);
        var lesson = await _uow.Lessons.GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Dal.Lesson), id);
        return _mapper.Map<LessonDTO>(lesson);
    }

    public async Task<LessonDTO> AddLessonAsync(CreateLessonDTO dto)
    {
        RequireRole(UserRole.Administrator, UserRole.Editor);
        await ValidateAsync(dto);
        await CheckConflictAsync(dto, excludeId: null);

        var lesson = _mapper.Map<Dal.Lesson>(dto);
        await _uow.Lessons.AddAsync(lesson);
        await _uow.SaveAsync();

        // після збереження EF заповнив Id — підтягуємо з Include
        var created = await _uow.Lessons.GetByIdAsync(lesson.Id)
            ?? throw new NotFoundException(nameof(Dal.Lesson), lesson.Id);
        return _mapper.Map<LessonDTO>(created);
    }

    public async Task<LessonDTO> UpdateLessonAsync(int id, CreateLessonDTO dto)
    {
        RequireRole(UserRole.Administrator, UserRole.Editor);
        var lesson = await _uow.Lessons.GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Dal.Lesson), id);

        await ValidateAsync(dto);
        await CheckConflictAsync(dto, excludeId: id);

        _mapper.Map(dto, lesson);
        _uow.Lessons.Update(lesson);
        await _uow.SaveAsync();

        var updated = await _uow.Lessons.GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Dal.Lesson), id);
        return _mapper.Map<LessonDTO>(updated);
    }

    public async Task DeleteLessonAsync(int id)
    {
        RequireRole(UserRole.Administrator, UserRole.Editor);
        var lesson = await _uow.Lessons.GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Dal.Lesson), id);

        _uow.Lessons.Delete(lesson);
        await _uow.SaveAsync();
    }

    public async Task<IEnumerable<TeacherDTO>> GetAllTeachersAsync()
    {
        RequireRole(UserRole.Administrator, UserRole.ManagementStaff, UserRole.Editor);
        var teachers = await _uow.Teachers.GetAllAsync();
        return _mapper.Map<IEnumerable<TeacherDTO>>(teachers);
    }

    public async Task<IEnumerable<GroupDTO>> GetAllGroupsAsync()
    {
        RequireAuth();
        var groups = await _uow.Groups.GetAllAsync();
        return _mapper.Map<IEnumerable<GroupDTO>>(groups);
    }

    public async Task<GroupDTO> AddGroupAsync(CreateGroupDTO dto)
    {
        RequireRole(UserRole.Administrator, UserRole.Editor);
        if (await _uow.Departments.GetByIdAsync(dto.DepartmentId) is null)
            throw new NotFoundException(nameof(Dal.Department), dto.DepartmentId);

        var group = _mapper.Map<Dal.Group>(dto);
        await _uow.Groups.AddAsync(group);
        await _uow.SaveAsync();
        return _mapper.Map<GroupDTO>(group);
    }

    public async Task<IEnumerable<ClassroomDTO>> GetAllClassroomsAsync()
    {
        RequireRole(UserRole.Administrator, UserRole.ManagementStaff, UserRole.Editor);
        var classrooms = await _uow.Classrooms.GetAllAsync();
        return _mapper.Map<IEnumerable<ClassroomDTO>>(classrooms);
    }

    public async Task<ClassroomDTO> AddClassroomAsync(CreateClassroomDTO dto)
    {
        RequireRole(UserRole.Administrator, UserRole.Editor);
        var classroom = _mapper.Map<Dal.Classroom>(dto);
        await _uow.Classrooms.AddAsync(classroom);
        await _uow.SaveAsync();
        return _mapper.Map<ClassroomDTO>(classroom);
    }

    public async Task<IEnumerable<DisciplineDTO>> GetAllDisciplinesAsync()
    {
        RequireRole(UserRole.Administrator, UserRole.ManagementStaff, UserRole.Editor);
        var disciplines = await _uow.Disciplines.GetAllAsync();
        return _mapper.Map<IEnumerable<DisciplineDTO>>(disciplines);
    }

    public async Task<DisciplineDTO> AddDisciplineAsync(CreateDisciplineDTO dto)
    {
        RequireRole(UserRole.Administrator, UserRole.Editor);
        var discipline = _mapper.Map<Dal.Discipline>(dto);
        await _uow.Disciplines.AddAsync(discipline);
        await _uow.SaveAsync();
        return _mapper.Map<DisciplineDTO>(discipline);
    }

    public async Task<IEnumerable<DepartmentDTO>> GetAllDepartmentsAsync()
    {
        RequireRole(UserRole.Administrator, UserRole.ManagementStaff, UserRole.Editor);
        var departments = await _uow.Departments.GetAllAsync();
        return _mapper.Map<IEnumerable<DepartmentDTO>>(departments);
    }

    public async Task<DepartmentDTO> AddDepartmentAsync(CreateDepartmentDTO dto)
    {
        RequireRole(UserRole.Administrator, UserRole.Editor);
        var department = _mapper.Map<Dal.Department>(dto);
        await _uow.Departments.AddAsync(department);
        await _uow.SaveAsync();
        return _mapper.Map<DepartmentDTO>(department);
    }

    // Перевіряємо що Teacher/Group/Classroom/Discipline існують в БД
    // GetByIdAsync повертає null якщо не знайдено — кидаємо NotFoundException
    private async Task ValidateAsync(CreateLessonDTO dto)
    {
        if (dto.LessonNumber is < 1 or > 8)
            throw new ValidationException("Номер пари має бути від 1 до 8.");

        if (await _uow.Teachers.GetByIdAsync(dto.TeacherId) is null)
            throw new NotFoundException(nameof(Dal.Teacher), dto.TeacherId);

        if (await _uow.Groups.GetByIdAsync(dto.GroupId) is null)
            throw new NotFoundException(nameof(Dal.Group), dto.GroupId);

        if (await _uow.Classrooms.GetByIdAsync(dto.ClassroomId) is null)
            throw new NotFoundException(nameof(Dal.Classroom), dto.ClassroomId);

        if (await _uow.Disciplines.GetByIdAsync(dto.DisciplineId) is null)
            throw new NotFoundException(nameof(Dal.Discipline), dto.DisciplineId);
    }

    private async Task CheckConflictAsync(CreateLessonDTO dto, int? excludeId)
    {
        var slot = await _uow.Lessons.GetByDayAsync(dto.DayOfWeek);

        var conflict = slot.Any(l =>
            l.LessonNumber == dto.LessonNumber &&
            l.IsOddWeek == dto.IsOddWeek &&
            (excludeId == null || l.Id != excludeId) &&
            (l.TeacherId == dto.TeacherId ||
             l.GroupId == dto.GroupId ||
             l.ClassroomId == dto.ClassroomId));

        if (conflict)
            throw new ConflictException(
                "Конфлікт: викладач, група або аудиторія вже зайняті в цей слот.");
    }
}
