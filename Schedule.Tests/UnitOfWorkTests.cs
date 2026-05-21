using Microsoft.EntityFrameworkCore;
using Schedule.DAL.Context;
using Schedule.DAL.Entities;
using Schedule.DAL.Repositories;
using Schedule.DAL.Repositories.Interfaces;

namespace Schedule.Tests;

public class UnitOfWorkTests
{
    private static ScheduleContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ScheduleContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new ScheduleContext(options);
    }

    [Fact]
    public async Task GenericRepositories_AddAndRetrieve()
    {
        using var context = CreateContext(nameof(GenericRepositories_AddAndRetrieve));
        using var uow = new UnitOfWork(context);

        var dept = new Department { Name = "Computer Science" };
        await uow.Departments.AddAsync(dept);
        await uow.SaveAsync();

        var all = await uow.Departments.GetAllAsync();
        Assert.Single(all);
        Assert.Equal("Computer Science", all.First().Name);
    }

    [Fact]
    public async Task GenericRepositories_GetById()
    {
        using var context = CreateContext(nameof(GenericRepositories_GetById));
        using var uow = new UnitOfWork(context);

        var classroom = new Classroom { Number = "101", Building = "A", Capacity = 30 };
        await uow.Classrooms.AddAsync(classroom);
        await uow.SaveAsync();

        var found = await uow.Classrooms.GetByIdAsync(classroom.Id);
        Assert.NotNull(found);
        Assert.Equal("101", found.Number);
    }

    [Fact]
    public async Task GenericRepositories_UpdateAndDelete()
    {
        using var context = CreateContext(nameof(GenericRepositories_UpdateAndDelete));
        using var uow = new UnitOfWork(context);

        var discipline = new Discipline { Name = "Math" };
        await uow.Disciplines.AddAsync(discipline);
        await uow.SaveAsync();

        discipline.Name = "Advanced Math";
        uow.Disciplines.Update(discipline);
        await uow.SaveAsync();

        var updated = await uow.Disciplines.GetByIdAsync(discipline.Id);
        Assert.Equal("Advanced Math", updated!.Name);

        uow.Disciplines.Delete(updated);
        await uow.SaveAsync();

        var deleted = await uow.Disciplines.GetByIdAsync(discipline.Id);
        Assert.Null(deleted);
    }

    [Fact]
    public async Task LessonRepository_GetByGroup()
    {
        using var context = CreateContext(nameof(LessonRepository_GetByGroup));
        using var uow = new UnitOfWork(context);

        var dept = new Department { Name = "CS" };
        await uow.Departments.AddAsync(dept);
        await uow.SaveAsync();

        var group = new Group { Name = "CS-101", DepartmentId = dept.Id };
        await uow.Groups.AddAsync(group);

        var teacher = new Teacher
        {
            FirstName = "Ivan",
            LastName = "Petrov",
            Email = "ivan@example.com",
            DepartmentId = dept.Id
        };
        context.Teachers.Add(teacher);

        var classroom = new Classroom { Number = "201", Building = "B", Capacity = 25 };
        await uow.Classrooms.AddAsync(classroom);

        var discipline = new Discipline { Name = "Algorithms" };
        await uow.Disciplines.AddAsync(discipline);
        await uow.SaveAsync();

        var lesson = new Lesson
        {
            DayOfWeek = DayOfWeek.Monday,
            LessonNumber = 1,
            IsOddWeek = true,
            GroupId = group.Id,
            TeacherId = teacher.Id,
            ClassroomId = classroom.Id,
            DisciplineId = discipline.Id
        };
        context.Lessons.Add(lesson);
        await uow.SaveAsync();

        var lessons = await uow.Lessons.GetByGroupAsync(group.Id);
        Assert.Single(lessons);
        Assert.Equal("Algorithms", lessons.First().Discipline.Name);
    }

    [Fact]
    public async Task TeacherRepository_GetByDepartment()
    {
        using var context = CreateContext(nameof(TeacherRepository_GetByDepartment));
        using var uow = new UnitOfWork(context);

        var dept = new Department { Name = "Physics" };
        await uow.Departments.AddAsync(dept);
        await uow.SaveAsync();

        context.Teachers.Add(new Teacher
        {
            FirstName = "Olena",
            LastName = "Shevchenko",
            Email = "olena@example.com",
            DepartmentId = dept.Id
        });
        context.Teachers.Add(new Teacher
        {
            FirstName = "Dmytro",
            LastName = "Koval",
            Email = "dmytro@example.com",
            DepartmentId = dept.Id
        });
        await uow.SaveAsync();

        var teachers = await uow.Teachers.GetByDepartmentAsync(dept.Id);
        Assert.Equal(2, teachers.Count());
    }

    [Fact]
    public async Task UnitOfWork_SharesSameContext()
    {
        using var context = CreateContext(nameof(UnitOfWork_SharesSameContext));
        using var uow = new UnitOfWork(context);

        var dept = new Department { Name = "History" };
        await uow.Departments.AddAsync(dept);
        await uow.SaveAsync();

        var group = new Group { Name = "H-201", DepartmentId = dept.Id };
        await uow.Groups.AddAsync(group);
        await uow.SaveAsync();

        var groups = await uow.Groups.GetAllAsync();
        Assert.Single(groups);
        Assert.Equal(dept.Id, groups.First().DepartmentId);
    }
}