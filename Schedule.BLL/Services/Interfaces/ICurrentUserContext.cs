using Schedule.BLL.DTO;

namespace Schedule.BLL.Services.Interfaces;

public interface ICurrentUserContext
{
    UserDTO? CurrentUser { get; }
    bool IsAuthenticated { get; }
    void SetUser(UserDTO user);
    void Clear();
}
