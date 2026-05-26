using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Schedule.API.ViewModels;
using Schedule.BLL.Services.Interfaces;

namespace Schedule.API.Controllers;

[ApiController]
[Route("api/stats")]
[Authorize(Roles = "Administrator,ManagementStaff")]
public class StatisticsController : ControllerBase
{
    private readonly IStatisticsService _statisticsService;
    private readonly IMapper _mapper;

    public StatisticsController(IStatisticsService statisticsService, IMapper mapper)
    {
        _statisticsService = statisticsService;
        _mapper = mapper;
    }

    // Загальна статистика
    [HttpGet]
    public async Task<IActionResult> GetOverall()
    {
        var stats = await _statisticsService.GetOverallAsync();
        return Ok(_mapper.Map<StatisticsViewModel>(stats));
    }

    // Статистика по всіх кафедрах
    [HttpGet("departments")]
    public async Task<IActionResult> GetAllDepartments()
    {
        var stats = await _statisticsService.GetAllDepartmentsAsync();
        return Ok(stats);
    }

    // Статистика по всіх викладачах
    [HttpGet("teachers")]
    public async Task<IActionResult> GetAllTeachers()
    {
        var stats = await _statisticsService.GetAllTeachersAsync();
        return Ok(stats);
    }

    // Статистика по всіх групах
    [HttpGet("groups")]
    public async Task<IActionResult> GetAllGroups()
    {
        var stats = await _statisticsService.GetAllGroupsAsync();
        return Ok(stats);
    }

    // Статистика по всіх дисциплінах
    [HttpGet("disciplines")]
    public async Task<IActionResult> GetAllDisciplines()
    {
        var stats = await _statisticsService.GetAllDisciplinesAsync();
        return Ok(stats);
    }

    // Найзавантаженіший день
    [HttpGet("busiest-day")]
    public async Task<IActionResult> GetBusiestDay()
    {
        var (day, count) = await _statisticsService.GetBusiestDayAsync();
        return Ok(new { Day = day.ToString(), LessonCount = count });
    }
}