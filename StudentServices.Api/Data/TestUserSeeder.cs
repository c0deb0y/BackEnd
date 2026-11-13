using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StudentServices.Api.Models;

namespace StudentServices.Api.Data;

public static class TestUserSeeder
{
    public static async Task SeedAsync(StudentDbContext db, IPasswordHasher<User> hasher)
    {
        foreach (var (username, password, role) in new[]
        {
            ("admin", "AdminTest!2026", Roles.Admin),
            ("user", "UserTest!2026", Roles.User)
        })
        {
            if (await db.Users.AnyAsync(user => user.Username == username))
            {
                Console.WriteLine($"Test user '{username}' already exists; credentials left unchanged.");
                continue;
            }
            var user = new User { Username = username, Role = role };
            user.PasswordHash = hasher.HashPassword(user, password);
            db.Users.Add(user);
            await db.SaveChangesAsync();
            Console.WriteLine($"Test username: {username} | Password: {password} | Role: {role}");
        }
    }
}
