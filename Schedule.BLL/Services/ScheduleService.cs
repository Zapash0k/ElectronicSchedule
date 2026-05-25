using AutoMapper;
using Schedule.BLL.DTO;
using Schedule.BLL.Exceptions;
using Schedule.BLL.Services.Interfaces;
using Schedule.DAL.Entities;
using Schedule.DAL.Repositories.Interfaces;

namespace Schedule.BLL.Services;

public class ScheduleService : IScheduleService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public ScheduleService(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    // Повертає розклад з фільтрацією — фільтруємо в памяті після GetAllAsync
    public async Task<IEnumerable<LessonDTO>> GetScheduleAsync(FilterDTO filter)
    {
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
        var lessons = await _uow.Lessons.GetByGroupAsync(groupId);
        return _mapper.Map<IEnumerable<LessonDTO>>(lessons);
    }

    public async Task<IEnumerable<LessonDTO>> GetByTeacherAsync(int teacherId)
    {
        var lessons = await _uow.Lessons.GetByTeacherAsync(teacherId);
        return _mapper.Map<IEnumerable<LessonDTO>>(lessons);
    }

    public async Task<LessonDTO> GetByIdAsync(int id)
    {
        var lesson = await _uow.Lessons.GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Lesson), id);
        return _mapper.Map<LessonDTO>(lesson);
    }

    public async Task<LessonDTO> AddLessonAsync(CreateLessonDTO dto)
    {
        await ValidateAsync(dto);
        await CheckConflictAsync(dto, excludeId: null);

        var lesson = _mapper.Map<Lesson>(dto);
        await _uow.Lessons.AddAsync(lesson);
        await _uow.SaveAsync();

        // після збереження EF заповнив Id — підтягуємо з Include
        var created = await _uow.Lessons.GetByIdAsync(lesson.Id)
            ?? throw new NotFoundException(nameof(Lesson), lesson.Id);
        return _mapper.Map<LessonDTO>(created);
    }

    public async Task<LessonDTO> UpdateLessonAsync(int id, CreateLessonDTO dto)
    {
        var lesson = await _uow.Lessons.GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Lesson), id);

        await ValidateAsync(dto);
        await CheckConflictAsync(dto, excludeId: id);

        _mapper.Map(dto, lesson);
        _uow.Lessons.Update(lesson);
        await _uow.SaveAsync();

        var updated = await _uow.Lessons.GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Lesson), id);
        return _mapper.Map<LessonDTO>(updated);
    }

    public async Task DeleteLessonAsync(int id)
    {
        var lesson = await _uow.Lessons.GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Lesson), id);

        _uow.Lessons.Delete(lesson);
        await _uow.SaveAsync();
    }

    public async Task<IEnumerable<TeacherDTO>> GetAllTeachersAsync()
    {
        var teachers = await _uow.Teachers.GetAllAsync();
        return _mapper.Map<IEnumerable<TeacherDTO>>(teachers);
    }

    public async Task<IEnumerable<GroupDTO>> GetAllGroupsAsync()
    {
        var groups = await _uow.Groups.GetAllAsync();
        return _mapper.Map<IEnumerable<GroupDTO>>(groups);
    }

    public async Task<GroupDTO> AddGroupAsync(CreateGroupDTO dto)
    {
        if (await _uow.Departments.GetByIdAsync(dto.DepartmentId) is null)
            throw new NotFoundException(nameof(Department), dto.DepartmentId);

        var group = _mapper.Map<Group>(dto);
        await _uow.Groups.AddAsync(group);
        await _uow.SaveAsync();
        return _mapper.Map<GroupDTO>(group);
    }

    public async Task<IEnumerable<ClassroomDTO>> GetAllClassroomsAsync()
    {
        var classrooms = await _uow.Classrooms.GetAllAsync();
        return _mapper.Map<IEnumerable<ClassroomDTO>>(classrooms);
    }

    public async Task<ClassroomDTO> AddClassroomAsync(CreateClassroomDTO dto)
    {
        var classroom = _mapper.Map<Classroom>(dto);
        await _uow.Classrooms.AddAsync(classroom);
        await _uow.SaveAsync();
        return _mapper.Map<ClassroomDTO>(classroom);
    }

    public async Task<IEnumerable<DisciplineDTO>> GetAllDisciplinesAsync()
    {
        var disciplines = await _uow.Disciplines.GetAllAsync();
        return _mapper.Map<IEnumerable<DisciplineDTO>>(disciplines);
    }

    public async Task<DisciplineDTO> AddDisciplineAsync(CreateDisciplineDTO dto)
    {
        var discipline = _mapper.Map<Discipline>(dto);
        await _uow.Disciplines.AddAsync(discipline);
        await _uow.SaveAsync();
        return _mapper.Map<DisciplineDTO>(discipline);
    }

    public async Task<IEnumerable<DepartmentDTO>> GetAllDepartmentsAsync()
    {
        var departments = await _uow.Departments.GetAllAsync();
        return _mapper.Map<IEnumerable<DepartmentDTO>>(departments);
    }

    public async Task<DepartmentDTO> AddDepartmentAsync(CreateDepartmentDTO dto)
    {
        var department = _mapper.Map<Department>(dto);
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
            throw new NotFoundException(nameof(Teacher), dto.TeacherId);

        if (await _uow.Groups.GetByIdAsync(dto.GroupId) is null)
            throw new NotFoundException(nameof(Group), dto.GroupId);

        if (await _uow.Classrooms.GetByIdAsync(dto.ClassroomId) is null)
            throw new NotFoundException(nameof(Classroom), dto.ClassroomId);

        if (await _uow.Disciplines.GetByIdAsync(dto.DisciplineId) is null)
            throw new NotFoundException(nameof(Discipline), dto.DisciplineId);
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
