using Schedule.BLL.DTO;

namespace Schedule.BLL.Services.Interfaces;

public interface IUserService
{
    Task<UserDTO> RegisterAsync(RegisterDTO dto);
    Task<TokenDTO> LoginAsync(LoginDTO dto);
    Task<UserDTO?> GetByIdAsync(int id);
    Task<IEnumerable<UserDTO>> GetAllAsync();
    Task DeleteAsync(int id);
    Task<UserDTO> ChangeRoleAsync(int id, ChangeRoleDTO dto);
    Task<UserDTO?> GetByEmailAsync(string email);
    UserDTO? ValidateToken(string token);

    // For registration/role change — no auth required
    Task<IEnumerable<GroupDTO>> GetGroupsForRegistrationAsync();
    Task<IEnumerable<DepartmentDTO>> GetDepartmentsForRegistrationAsync();
}
