using Schedule.BLL.DTO;
using Schedule.BLL.Services.Interfaces;

namespace Schedule.BLL.Services;

public class CurrentUserContext : ICurrentUserContext
{
    public UserDTO? CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser != null;

    public void SetUser(UserDTO user) => CurrentUser = user;
    public void Clear() => CurrentUser = null;
}
