using EventManagement.Domain.Constants;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EventManagement.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<AppDbContext>>();

        var context = services.GetRequiredService<AppDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        if (context.Database.IsRelational())
        {
            await context.Database.MigrateAsync();
        }
        else
        {
            await context.Database.EnsureCreatedAsync();
        }

        // 1. Seed Roles
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
                logger.LogInformation("Seeded role: {Role}", role);
            }
        }

        // 2. Seed Default Users
        var admin = await EnsureUserAsync(
            userManager,
            email: "admin@samaroh.com",
            password: "Admin@123!",
            fullName: "Samaroh Super Admin",
            department: "Platform Administration",
            role: AppRoles.Admin,
            logger);

        var organiser = await EnsureUserAsync(
            userManager,
            email: "organiser@samaroh.com",
            password: "Organiser@123!",
            fullName: "Priya Sharma",
            department: "Events Operations",
            role: AppRoles.Organiser,
            logger);

        await EnsureUserAsync(
            userManager,
            email: "participant@samaroh.com",
            password: "Participant@123!",
            fullName: "Rahul Verma",
            department: "Engineering",
            role: AppRoles.Participant,
            logger);

        // 3. Seed Event Categories
        if (!await context.EventCategories.AnyAsync())
        {
            var categories = new List<EventCategory>
            {
                new() { Name = "Conference", Description = "Large-scale industry and leadership conferences" },
                new() { Name = "Training", Description = "Instructor-led technical and soft-skill trainings" },
                new() { Name = "Workshop", Description = "Hands-on interactive sessions and labs" },
                new() { Name = "Webinar", Description = "Live online knowledge sharing sessions" },
                new() { Name = "Hackathon", Description = "Competitive coding and innovation sprints" },
                new() { Name = "Cultural", Description = "Team building, annual day, and cultural celebrations" }
            };

            await context.EventCategories.AddRangeAsync(categories);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} event categories.", categories.Count);
        }

        // 4. Seed Sample Events
        if (!await context.Events.AnyAsync())
        {
            var categoryMap = await context.EventCategories.ToDictionaryAsync(c => c.Name, c => c.Id);
            var organiserId = organiser?.Id ?? admin!.Id;
            var now = DateTime.UtcNow;

            var events = new List<Event>
            {
                new()
                {
                    Title = "Samaroh Annual Tech Summit 2026",
                    Description = "Flagship annual technology conference covering cloud-native .NET, AI engineering, and enterprise architecture.",
                    Location = "Bengaluru Convention Centre, Hall A",
                    StartDate = now.AddDays(14),
                    EndDate = now.AddDays(14).AddHours(8),
                    Capacity = 150,
                    Status = EventStatus.Published,
                    CategoryId = categoryMap["Conference"],
                    OrganiserId = organiserId
                },
                new()
                {
                    Title = "Clean Architecture & EF Core Deep Dive",
                    Description = "Full-day practical workshop on building maintainable ASP.NET Core 8 Web APIs with EF Core and xUnit.",
                    Location = "Online / MS Teams",
                    StartDate = now.AddDays(7),
                    EndDate = now.AddDays(7).AddHours(5),
                    Capacity = 40,
                    Status = EventStatus.Published,
                    CategoryId = categoryMap["Workshop"],
                    OrganiserId = organiserId
                },
                new()
                {
                    Title = "InnovateX 24-Hour Hackathon",
                    Description = "Cross-functional hackathon focused on sustainable green tech and automation solutions.",
                    Location = "Hyderabad Innovation Hub",
                    StartDate = now.AddDays(21),
                    EndDate = now.AddDays(22),
                    Capacity = 60,
                    Status = EventStatus.Published,
                    CategoryId = categoryMap["Hackathon"],
                    OrganiserId = organiserId
                },
                new()
                {
                    Title = "Leadership & Communication Mastery",
                    Description = "Executive training session for emerging engineering leads and project managers.",
                    Location = "Pune Training Room 3",
                    StartDate = now.AddDays(30),
                    EndDate = now.AddDays(30).AddHours(4),
                    Capacity = 25,
                    Status = EventStatus.Draft,
                    CategoryId = categoryMap["Training"],
                    OrganiserId = organiserId
                }
            };

            await context.Events.AddRangeAsync(events);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} sample events.", events.Count);
        }
    }

    private static async Task<ApplicationUser?> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string department,
        string role,
        ILogger logger)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is not null)
            return user;

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            Department = department,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, role);
            logger.LogInformation("Seeded default {Role} user: {Email}", role, email);
            return user;
        }

        logger.LogWarning(
            "Failed to seed {Role} user {Email}: {Errors}",
            role,
            email,
            string.Join(", ", result.Errors.Select(e => e.Description)));
        return null;
    }
}
