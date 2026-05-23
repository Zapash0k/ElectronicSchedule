using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Schedule.API.ViewModels;
using Schedule.BLL.Exceptions;
using Schedule.BLL.Services.Interfaces;

namespace Schedule.API.Controllers;

[ApiController]
[Route("api/stats")]
[Authorize(Roles = "Administrator,ManagerStaff")]
public class StatisticsController : ControllerBase
{
    private readonly IStatisticsService _statisticsService;
    private readonly IMapper _mapper;

    public StatisticsController(IStatisticsService statisticsService, IMapper mapper)
    {
        _statisticsService = statisticsService;
        _mapper = mapper;
    }

    [HttpGet]
    public async Task<IActionResult> GetOverall()
    {
        var stats = await _statisticsService.GetOverallAsync();
        return Ok(_mapper.Map<StatisticsViewModel>(stats));
    }

    [HttpGet("department/{id}")]
    public async Task<IActionResult> GetByDepartment(int id)
    {
        try
        {
            var stats = await _statisticsService.GetByDepartmentAsync(id);
            return Ok(_mapper.Map<StatisticsViewModel>(stats));
        }
        catch (NotFoundException ex) { return NotFound(ex.Message); }
    }

    [HttpGet("teacher/{id}")]
    public async Task<IActionResult> GetTeacherLoad(int id)
    {
        try
        {
            var stats = await _statisticsService.GetTeacherLoadAsync(id);
            return Ok(_mapper.Map<StatisticsViewModel>(stats));
        }
        catch (NotFoundException ex) { return NotFound(ex.Message); }
    }

    [HttpGet("busiest-day")]
    public async Task<IActionResult> GetBusiestDay()
    {
        var (day, count) = await _statisticsService.GetBusiestDayAsync();
        return Ok(new { Day = day.ToString(), LessonCount = count });
    }
}
