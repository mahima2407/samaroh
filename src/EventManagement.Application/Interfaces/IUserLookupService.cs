namespace EventManagement.Application.Interfaces;

public record UserSummary(string Id, string FullName, string Email);

public interface IUserLookupService
{
    Task<Dictionary<string, UserSummary>> GetUsersByIdsAsync(
        IEnumerable<string> userIds,
        CancellationToken cancellationToken = default);
}
