using System.Net;

namespace Schedule.BLL.Exceptions;

public class ForbiddenException : ScheduleException
{
    public ForbiddenException()
        : base("Недостатньо прав для виконання цієї дії.", HttpStatusCode.Forbidden) { }

    public ForbiddenException(string message)
        : base(message, HttpStatusCode.Forbidden) { }
}
