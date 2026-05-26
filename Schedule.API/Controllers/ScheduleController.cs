using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Schedule.API.ViewModels;
using Schedule.BLL.DTO;
using Schedule.BLL.Services.Interfaces;

namespace Schedule.API.Controllers;

[ApiController]
[Route("api/schedule")]
[Authorize] // неавторизовані не мають доступу взагалі
public class ScheduleController : ControllerBase
{
    private readonly IScheduleService _scheduleService;
    private readonly IMapper _mapper;

    public ScheduleController(IScheduleService scheduleService, IMapper mapper)
    {
        _scheduleService = scheduleService;
        _mapper = mapper;
    }

    // Загальний розклад з усіма фільтрами (аудиторії, групи, викладачі, дисципліни)
    // Тільки Адміністратор та Управлінський склад
    [HttpGet]
    [Authorize(Roles = "Administrator,ManagementStaff")]
    public async Task<IActionResult> GetSchedule([FromQuery] FilterViewModel vm)
    {
        var filter = _mapper.Map<FilterDTO>(vm);
        var lessons = await _scheduleService.GetScheduleAsync(filter);
        return Ok(_mapper.Map<IEnumerable<LessonViewModel>>(lessons));
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Administrator,ManagementStaff,Editor")]
    public async Task<IActionResult> GetById(int id)
    {
        var lesson = await _scheduleService.GetByIdAsync(id);
        return Ok(_mapper.Map<LessonViewModel>(lesson));
    }

    // Розклад викладача — Адміністратор, Управлінський склад, Викладачі
    [HttpGet("teacher/{id}")]
    [Authorize(Roles = "Administrator,ManagementStaff,Teacher")]
    public async Task<IActionResult> GetByTeacher(int id)
    {
        var lessons = await _scheduleService.GetByTeacherAsync(id);
        return Ok(_mapper.Map<IEnumerable<LessonViewModel>>(lessons));
    }

    // Розклад групи — усі авторизовані (включно зі Студентами)
    [HttpGet("group/{id}")]
    public async Task<IActionResult> GetByGroup(int id)
    {
        var lessons = await _scheduleService.GetByGroupAsync(id);
        return Ok(_mapper.Map<IEnumerable<LessonViewModel>>(lessons));
    }

    // ─── Редагування (тільки Адміністратор та Редактор) ──────────────────────

    [HttpPost]
    [Authorize(Roles = "Administrator,Editor")]
    public async Task<IActionResult> AddLesson([FromBody] CreateLessonViewModel vm)
    {
        var dto = _mapper.Map<CreateLessonDTO>(vm);
        var created = await _scheduleService.AddLessonAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id },
            _mapper.Map<LessonViewModel>(created));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Administrator,Editor")]
    public async Task<IActionResult> UpdateLesson(int id, [FromBody] CreateLessonViewModel vm)
    {
        var dto = _mapper.Map<CreateLessonDTO>(vm);
        var updated = await _scheduleService.UpdateLessonAsync(id, dto);
        return Ok(_mapper.Map<LessonViewModel>(updated));
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Administrator,Editor")]
    public async Task<IActionResult> DeleteLesson(int id)
    {
        await _scheduleService.DeleteLessonAsync(id);
        return NoContent();
    }

    // ─── Довідникові дані ─────────────────────────────────────────────────────

    [HttpGet("teachers")]
    [Authorize(Roles = "Administrator,ManagementStaff,Teacher")]
    public async Task<IActionResult> GetTeachers()
    {
        var teachers = await _scheduleService.GetAllTeachersAsync();
        return Ok(_mapper.Map<IEnumerable<TeacherViewModel>>(teachers));
    }

    [HttpGet("groups")]
    public async Task<IActionResult> GetGroups()
    {
        var groups = await _scheduleService.GetAllGroupsAsync();
        return Ok(_mapper.Map<IEnumerable<GroupViewModel>>(groups));
    }

    [HttpPost("groups")]
    [Authorize(Roles = "Administrator,Editor")]
    public async Task<IActionResult> AddGroup([FromBody] CreateGroupViewModel vm)
    {
        var dto = _mapper.Map<CreateGroupDTO>(vm);
        var created = await _scheduleService.AddGroupAsync(dto);
        return Ok(_mapper.Map<GroupViewModel>(created));
    }

    [HttpGet("classrooms")]
    [Authorize(Roles = "Administrator,ManagementStaff,Editor")]
    public async Task<IActionResult> GetClassrooms()
    {
        var classrooms = await _scheduleService.GetAllClassroomsAsync();
        return Ok(_mapper.Map<IEnumerable<ClassroomViewModel>>(classrooms));
    }

    [HttpPost("classrooms")]
    [Authorize(Roles = "Administrator,Editor")]
    public async Task<IActionResult> AddClassroom([FromBody] CreateClassroomViewModel vm)
    {
        var dto = _mapper.Map<CreateClassroomDTO>(vm);
        var created = await _scheduleService.AddClassroomAsync(dto);
        return Ok(_mapper.Map<ClassroomViewModel>(created));
    }

    [HttpGet("disciplines")]
    [Authorize(Roles = "Administrator,ManagementStaff,Editor")]
    public async Task<IActionResult> GetDisciplines()
    {
        var disciplines = await _scheduleService.GetAllDisciplinesAsync();
        return Ok(_mapper.Map<IEnumerable<DisciplineViewModel>>(disciplines));
    }

    [HttpPost("disciplines")]
    [Authorize(Roles = "Administrator,Editor")]
    public async Task<IActionResult> AddDiscipline([FromBody] CreateDisciplineViewModel vm)
    {
        var dto = _mapper.Map<CreateDisciplineDTO>(vm);
        var created = await _scheduleService.AddDisciplineAsync(dto);
        return Ok(_mapper.Map<DisciplineViewModel>(created));
    }

    [HttpGet("departments")]
    [Authorize(Roles = "Administrator,ManagementStaff,Editor")]
    public async Task<IActionResult> GetDepartments()
    {
        var departments = await _scheduleService.GetAllDepartmentsAsync();
        return Ok(_mapper.Map<IEnumerable<DepartmentViewModel>>(departments));
    }

    [HttpPost("departments")]
    [Authorize(Roles = "Administrator,Editor")]
    public async Task<IActionResult> AddDepartment([FromBody] CreateDepartmentViewModel vm)
    {
        var dto = _mapper.Map<CreateDepartmentDTO>(vm);
        var created = await _scheduleService.AddDepartmentAsync(dto);
        return Ok(_mapper.Map<DepartmentViewModel>(created));
    }
}