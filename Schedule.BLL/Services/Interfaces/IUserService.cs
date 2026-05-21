using Schedule.BLL.DTO;
using Schedule.DAL.Entities;

namespace Schedule.BLL.Services.Interfaces;

public interface IUserService
{
    Task<UserDTO> RegisterAsync(RegisterDTO dto);
    Task<TokenDTO> LoginAsync(LoginDTO dto);
    Task<UserDTO?> GetByIdAsync(int id);
    Task<IEnumerable<UserDTO>> GetAllAsync();
    Task DeleteAsync(int id);
    Task<UserDTO> ChangeRoleAsync(int id, UserRole role);
    Task<UserDTO?> GetByEmailAsync(string email);
    UserDTO? ValidateToken(string token);
}
