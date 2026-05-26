using System.Net;

namespace Schedule.BLL.Exceptions;

public class UnauthorizedException : ScheduleException
{
    public UnauthorizedException()
        : base("Для доступу потрібно увійти в систему.", HttpStatusCode.Unauthorized) { }

    public UnauthorizedException(string message)
        : base(message, HttpStatusCode.Unauthorized) { }
}
