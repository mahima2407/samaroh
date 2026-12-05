using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public class UserLookupService(UserManager<ApplicationUser> userManager) : IUserLookupService
{
    public async Task<Dictionary<string, UserSummary>> GetUsersByIdsAsync(
        IEnumerable<string> userIds,
        CancellationToken cancellationToken = default)
    {
        var ids = userIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<string, UserSummary>();

        var users = await userManager.Users
            .Where(u => ids.Contains(u.Id))
            .Select(u => new UserSummary(u.Id, u.FullName, u.Email ?? string.Empty))
            .ToListAsync(cancellationToken);

        return users.ToDictionary(u => u.Id);
    }
}
