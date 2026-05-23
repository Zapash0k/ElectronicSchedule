using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Schedule.API.ViewModels;
using Schedule.BLL.DTO;
using Schedule.BLL.Exceptions;
using Schedule.BLL.Services.Interfaces;

namespace Schedule.API.Controllers;

[ApiController]
[Route("api/schedule")]
[Authorize]
public class ScheduleController : ControllerBase
{
    private readonly IScheduleService _scheduleService;
    private readonly IMapper _mapper;

    public ScheduleController(IScheduleService scheduleService, IMapper mapper)
    {
        _scheduleService = scheduleService;
        _mapper = mapper;
    }

    [HttpGet]
    public async Task<IActionResult> GetSchedule([FromQuery] FilterViewModel vm)
    {
        var filter = _mapper.Map<FilterDTO>(vm);
        var lessons = await _scheduleService.GetScheduleAsync(filter);
        return Ok(_mapper.Map<IEnumerable<LessonViewModel>>(lessons));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var lesson = await _scheduleService.GetByIdAsync(id);
            return Ok(_mapper.Map<LessonViewModel>(lesson));
        }
        catch (NotFoundException ex) { return NotFound(ex.Message); }
    }

    [HttpGet("teacher/{id}")]
    public async Task<IActionResult> GetByTeacher(int id)
    {
        var lessons = await _scheduleService.GetByTeacherAsync(id);
        return Ok(_mapper.Map<IEnumerable<LessonViewModel>>(lessons));
    }

    [HttpGet("group/{id}")]
    public async Task<IActionResult> GetByGroup(int id)
    {
        var lessons = await _scheduleService.GetByGroupAsync(id);
        return Ok(_mapper.Map<IEnumerable<LessonViewModel>>(lessons));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Editor")]
    public async Task<IActionResult> AddLesson([FromBody] CreateLessonViewModel vm)
    {
        try
        {
            var dto = _mapper.Map<CreateLessonDTO>(vm);
            var created = await _scheduleService.AddLessonAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id },
                _mapper.Map<LessonViewModel>(created));
        }
        catch (ValidationException ex) { return BadRequest(ex.Message); }
        catch (NotFoundException ex) { return NotFound(ex.Message); }
        catch (ConflictException ex) { return Conflict(ex.Message); }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,Editor")]
    public async Task<IActionResult> UpdateLesson(int id, [FromBody] CreateLessonViewModel vm)
    {
        try
        {
            var dto = _mapper.Map<CreateLessonDTO>(vm);
            var updated = await _scheduleService.UpdateLessonAsync(id, dto);
            return Ok(_mapper.Map<LessonViewModel>(updated));
        }
        catch (ValidationException ex) { return BadRequest(ex.Message); }
        catch (NotFoundException ex) { return NotFound(ex.Message); }
        catch (ConflictException ex) { return Conflict(ex.Message); }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin,Editor")]
    public async Task<IActionResult> DeleteLesson(int id)
    {
        try
        {
            await _scheduleService.DeleteLessonAsync(id);
            return NoContent();
        }
        catch (NotFoundException ex) { return NotFound(ex.Message); }
    }
}
