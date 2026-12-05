namespace EventManagement.Application.Exceptions;

public class NotFoundException(string message) : Exception(message);

public class BadRequestException : Exception
{
    public IEnumerable<string> Errors { get; }

    public BadRequestException(string message, IEnumerable<string>? errors = null) : base(message)
    {
        Errors = errors ?? [];
    }
}

public class ConflictException(string message) : Exception(message);

public class UnauthorizedException(string message) : Exception(message);

public class ForbiddenException(string message) : Exception(message);
