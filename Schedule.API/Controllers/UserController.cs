using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Schedule.API.ViewModels;
using Schedule.BLL.DTO;
using Schedule.BLL.Services.Interfaces;

namespace Schedule.API.Controllers;

[ApiController]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IMapper _mapper;

    public UserController(IUserService userService, IMapper mapper)
    {
        _userService = userService;
        _mapper = mapper;
    }

    [HttpPost("api/auth/register")]
    public async Task<ActionResult<UserViewModel>> Register([FromBody] RegisterViewModel model)
    {
        var dto = _mapper.Map<RegisterDTO>(model);
        var result = await _userService.RegisterAsync(dto);
        return Ok(_mapper.Map<UserViewModel>(result));
    }

    [HttpPost("api/auth/login")]
    public async Task<ActionResult<TokenViewModel>> Login([FromBody] LoginViewModel model)
    {
        var dto = _mapper.Map<LoginDTO>(model);
        var result = await _userService.LoginAsync(dto);
        return Ok(_mapper.Map<TokenViewModel>(result));
    }

    [Authorize]
    [HttpGet("api/users/{id}")]
    public async Task<ActionResult<UserViewModel>> GetById(int id)
    {
        var result = await _userService.GetByIdAsync(id);
        if (result == null)
            return NotFound();
        return Ok(_mapper.Map<UserViewModel>(result));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("api/users/{id}/role")]
    public async Task<ActionResult<UserViewModel>> ChangeRole(int id, [FromBody] ChangeRoleDTO dto)
    {
        var result = await _userService.ChangeRoleAsync(id, dto);
        return Ok(_mapper.Map<UserViewModel>(result));
    }
}
