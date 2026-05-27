using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Schedule.BLL.DTO;
using Schedule.BLL.Exceptions;
using Schedule.BLL.Services.Interfaces;
using Schedule.DAL.Repositories.Interfaces;
using Dal = Schedule.DAL.Entities;

namespace Schedule.BLL.Services;

public class UserService : IUserService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly JwtSettings _jwt;

    public UserService(IUnitOfWork uow, IMapper mapper, IOptions<JwtSettings> jwt)
    {
        _uow = uow;
        _mapper = mapper;
        _jwt = jwt.Value;
    }

    public async Task<UserDTO> RegisterAsync(RegisterDTO dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Email))
            throw new ValidationException("Email не може бути порожнім.");
        if (string.IsNullOrWhiteSpace(dto.Username))
            throw new ValidationException("Ім'я користувача не може бути порожнім.");
        if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)
            throw new ValidationException("Пароль має містити щонайменше 6 символів.");

        var existing = await FindByEmailAsync(dto.Email);
        if (existing != null)
            throw new ConflictException($"Користувач з email '{dto.Email}' вже існує.");

        var user = new Dal.User
        {
            Username = dto.Username,
            Email = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = (Dal.UserRole)dto.Role,
            GroupId = dto.Role == UserRole.Student ? dto.GroupId : null
        };

        await _uow.Users.AddAsync(user);
        await _uow.SaveAsync();

        // If registering as Teacher, create a Teacher entity linked to this user
        if (dto.Role == UserRole.Teacher && dto.DepartmentId.HasValue)
        {
            var teacher = new Dal.Teacher
            {
                FirstName = dto.FirstName ?? dto.Username,
                LastName = dto.LastName ?? string.Empty,
                Patronymic = dto.Patronymic,
                Email = dto.Email,
                DepartmentId = dto.DepartmentId.Value,
                UserId = user.Id
            };
            await _uow.Teachers.AddAsync(teacher);
            await _uow.SaveAsync();
        }

// Try to return with includes; fall back to basic mapping
        try
        {
            var created = await FindByIdWithIncludesAsync(user.Id);
            if (created != null) return _mapper.Map<UserDTO>(created);
        }
        catch { }
        return _mapper.Map<UserDTO>(user);
    }

    public async Task<TokenDTO> LoginAsync(LoginDTO dto)
    {
        var user = await FindByEmailAsync(dto.Email)
            ?? throw new NotFoundException("User", 0);

        if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new ValidationException("Невірний пароль.");

        return GenerateToken(user);
    }

    public async Task<UserDTO?> GetByIdAsync(int id)
    {
        var user = await FindByIdWithIncludesAsync(id);
        return user == null ? null : _mapper.Map<UserDTO>(user);
    }

    public async Task<IEnumerable<UserDTO>> GetAllAsync()
    {
        var users = await GetAllWithIncludesAsync();
        return _mapper.Map<IEnumerable<UserDTO>>(users);
    }

    public async Task DeleteAsync(int id)
    {
        var user = await _uow.Users.GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Dal.User), id);

        _uow.Users.Delete(user);
        await _uow.SaveAsync();
    }

    public async Task<UserDTO> ChangeRoleAsync(int id, ChangeRoleDTO dto)
    {
        var user = await _uow.Users.GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Dal.User), id);

        user.Role = (Dal.UserRole)dto.Role;
        user.GroupId = dto.Role == UserRole.Student ? dto.GroupId : null;

        _uow.Users.Update(user);

        // If changing to Teacher and no Teacher entity linked yet, create one
        if (dto.Role == UserRole.Teacher && dto.DepartmentId.HasValue)
        {
            var existingTeachers = await _uow.Teachers.GetAllAsync();
            var alreadyLinked = existingTeachers.Any(t => t.UserId == id);
            if (!alreadyLinked)
            {
                var teacher = new Dal.Teacher
                {
                    FirstName = dto.FirstName ?? user.Username,
                    LastName = dto.LastName ?? string.Empty,
                    Patronymic = dto.Patronymic,
                    Email = user.Email,
                    DepartmentId = dto.DepartmentId.Value,
                    UserId = id
                };
                await _uow.Teachers.AddAsync(teacher);
            }
        }

        await _uow.SaveAsync();

        // Try to return with includes; fall back to basic mapping
        try
        {
            var updated = await FindByIdWithIncludesAsync(id);
            if (updated != null) return _mapper.Map<UserDTO>(updated);
        }
        catch { }
        return _mapper.Map<UserDTO>(user);
    }

    public async Task<UserDTO?> GetByEmailAsync(string email)
    {
        var user = await FindByEmailAsync(email);
        return user == null ? null : _mapper.Map<UserDTO>(user);
    }

    public UserDTO? ValidateToken(string token)
    {
        var handler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_jwt.Secret);

        try
        {
            var principal = handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _jwt.Issuer,
                ValidateAudience = true,
                ValidAudience = _jwt.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            }, out _);

            var idClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var email = principal.FindFirst(ClaimTypes.Email)?.Value;
            var username = principal.FindFirst(ClaimTypes.Name)?.Value;
            var role = principal.FindFirst(ClaimTypes.Role)?.Value;

            if (idClaim == null || !int.TryParse(idClaim, out var id))
                return null;

            return new UserDTO
            {
                Id = id,
                Email = email ?? string.Empty,
                Username = username ?? string.Empty,
                Role = Enum.TryParse<UserRole>(role, out var parsed) ? parsed : UserRole.Student
            };
        }
        catch
        {
            return null;
        }
    }

    private TokenDTO GenerateToken(Dal.User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiry = DateTime.UtcNow.AddMinutes(_jwt.ExpiryMinutes);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            expires: expiry,
            signingCredentials: credentials);

        return new TokenDTO
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            Expiry = expiry
        };
    }

    public async Task<IEnumerable<GroupDTO>> GetGroupsForRegistrationAsync()
    {
        var groups = await _uow.Groups.GetAllAsync();
        return _mapper.Map<IEnumerable<GroupDTO>>(groups);
    }

    public async Task<IEnumerable<DepartmentDTO>> GetDepartmentsForRegistrationAsync()
    {
        var departments = await _uow.Departments.GetAllAsync();
        return _mapper.Map<IEnumerable<DepartmentDTO>>(departments);
    }

    private async Task<Dal.User?> FindByEmailAsync(string email)
    {
        var users = await GetAllWithIncludesAsync();
        return users.FirstOrDefault(u =>
            u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<List<Dal.User>> GetAllWithIncludesAsync()
    {
        var ctx = _uow.GetContext();
        return await ctx.Users
            .Include(u => u.Group)
            .Include(u => u.Teacher)
                .ThenInclude(t => t!.Department)
            .AsNoTracking()
            .ToListAsync();
    }

    private async Task<Dal.User?> FindByIdWithIncludesAsync(int id)
    {
        var ctx = _uow.GetContext();
        return await ctx.Users
            .Include(u => u.Group)
            .Include(u => u.Teacher)
                .ThenInclude(t => t!.Department)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);
    }
}
