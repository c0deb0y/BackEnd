using Microsoft.EntityFrameworkCore;
using StudentServices.Api.Models;

namespace StudentServices.Api.Data;

public sealed class StudentDbContext(DbContextOptions<StudentDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Course> Courses => Set<Course>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<User>();
        user.ToTable("Users", table => table.HasCheckConstraint("CK_Users_Role", "\"Role\" IN ('admin', 'user')"));
        user.HasKey(user => user.Id);
        user.Property(user => user.Username).HasMaxLength(100).IsRequired();
        user.HasIndex(user => user.Username).IsUnique();
        user.Property(user => user.PasswordHash).IsRequired();
        user.Property(user => user.Role).HasMaxLength(20).IsRequired();

        var student = modelBuilder.Entity<Student>();
        student.ToTable("Students");
        student.HasKey(student => student.Id);
        student.Property(student => student.Id)
            .HasDefaultValueSql("gen_random_uuid()");
        student.Property(student => student.FirstName).IsRequired();
        student.Property(student => student.LastName).IsRequired();
        student.Property(student => student.Department).IsRequired();
        student.HasMany(student => student.Courses)
            .WithMany()
            .UsingEntity<Dictionary<string, object>>(
                "StudentCourses",
                join => join.HasOne<Course>().WithMany().HasForeignKey("CourseId"),
                join => join.HasOne<Student>().WithMany().HasForeignKey("StudentId"),
                join => join.HasKey("StudentId", "CourseId"));

        var course = modelBuilder.Entity<Course>();
        course.ToTable("Courses");
        course.HasKey(course => course.Id);
        course.Property(course => course.Id).HasDefaultValueSql("gen_random_uuid()");
        course.Property(course => course.Name).IsRequired();
    }
}
