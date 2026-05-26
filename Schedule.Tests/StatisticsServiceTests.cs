using Moq;
using Schedule.BLL.DTO;
using Schedule.BLL.Exceptions;
using Schedule.BLL.Services;
using Schedule.BLL.Services.Interfaces;
using Schedule.DAL.Entities;
using Schedule.DAL.Repositories.Interfaces;

namespace Schedule.Tests;

public class StatisticsServiceTests
{
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<ILessonRepository> _lessons = new();
    private readonly Mock<IRepository<Discipline>> _disciplines = new();
    private readonly Mock<IRepository<Department>> _departments = new();
    private readonly Mock<ITeacherRepository> _teachers = new();
    private readonly Mock<IRepository<Group>> _groups = new();
    private readonly StatisticsService _svc;

    public StatisticsServiceTests()
    {
        _uow.Setup(u => u.Lessons).Returns(_lessons.Object);
        _uow.Setup(u => u.Disciplines).Returns(_disciplines.Object);
        _uow.Setup(u => u.Departments).Returns(_departments.Object);
        _uow.Setup(u => u.Teachers).Returns(_teachers.Object);
        _uow.Setup(u => u.Groups).Returns(_groups.Object);

        var ctx = new CurrentUserContext();
        ctx.SetUser(new UserDTO { Id = 1, Username = "admin", Email = "admin", Role = BLL.DTO.UserRole.Administrator });

        _svc = new StatisticsService(_uow.Object, ctx);
    }

    // --- GetOverall ---

    [Fact]
    public async Task GetOverallAsync_ReturnsCorrectTotalLessons()
    {
        // Arrange
        _lessons.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Lesson>
        {
            FakeLesson(1, DayOfWeek.Monday),
            FakeLesson(2, DayOfWeek.Tuesday),
            FakeLesson(3, DayOfWeek.Monday)
        });
        _disciplines.Setup(r => r.GetAllAsync())
            .ReturnsAsync(new List<Discipline> { new Discipline { Id = 1, Name = "Math" } });

        // Act
        var result = await _svc.GetOverallAsync();

        // Assert
        Assert.Equal(3, result.TotalLessons);
    }

    // --- GetAllDepartments ---

    [Fact]
    public async Task GetAllDepartmentsAsync_ReturnsOnlyDepartmentLessons()
    {
        // Arrange
        _departments.Setup(r => r.GetAllAsync())
            .ReturnsAsync(new List<Department> { new Department { Id = 1, Name = "CS" } });

        _teachers.Setup(r => r.GetAllAsync())
            .ReturnsAsync(new List<Teacher> { new Teacher { Id = 10, DepartmentId = 1 } });

        _lessons.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Lesson>
        {
            FakeLesson(1, DayOfWeek.Monday, teacherId: 10),
            FakeLesson(2, DayOfWeek.Monday, teacherId: 99) // other department — excluded
        });

        // Act
        var result = (await _svc.GetAllDepartmentsAsync()).ToList();

        // Assert
        Assert.Single(result);
        Assert.Equal(1, result[0].TotalLessons);
    }

    // --- GetAllTeachers ---

    [Fact]
    public async Task GetAllTeachersAsync_ReturnsTeacherLessons()
    {
        // Arrange
        _teachers.Setup(r => r.GetAllAsync())
            .ReturnsAsync(new List<Teacher> { new Teacher { Id = 1, FirstName = "A", LastName = "B" } });
        _lessons.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Lesson>
        {
            FakeLesson(1, DayOfWeek.Monday, teacherId: 1),
            FakeLesson(2, DayOfWeek.Wednesday, teacherId: 1)
        });

        // Act
        var result = (await _svc.GetAllTeachersAsync()).ToList();

        // Assert
        Assert.Single(result);
        Assert.Equal(2, result[0].TotalLessons);
    }

    // --- GetAllGroups ---

    [Fact]
    public async Task GetAllGroupsAsync_ReturnsGroupLessons()
    {
        // Arrange
        _groups.Setup(r => r.GetAllAsync())
            .ReturnsAsync(new List<Group> { new Group { Id = 1, Name = "КН-21" } });
        _lessons.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Lesson>
        {
            FakeLesson(1, DayOfWeek.Tuesday, groupId: 1),
            FakeLesson(2, DayOfWeek.Thursday, groupId: 1),
            FakeLesson(3, DayOfWeek.Friday, groupId: 1)
        });

        // Act
        var result = (await _svc.GetAllGroupsAsync()).ToList();

        // Assert
        Assert.Single(result);
        Assert.Equal(3, result[0].TotalLessons);
    }

    // --- GetBusiestDay ---

    [Fact]
    public async Task GetBusiestDayAsync_NoLessons_ReturnsMonday()
    {
        // Arrange
        _lessons.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Lesson>());

        // Act
        var (day, count) = await _svc.GetBusiestDayAsync();

        // Assert
        Assert.Equal(DayOfWeek.Monday, day);
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task GetBusiestDayAsync_WithLessons_ReturnsMostFrequentDay()
    {
        // Arrange
        _lessons.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Lesson>
        {
            FakeLesson(1, DayOfWeek.Monday),
            FakeLesson(2, DayOfWeek.Wednesday),
            FakeLesson(3, DayOfWeek.Wednesday),
            FakeLesson(4, DayOfWeek.Wednesday)
        });

        // Act
        var (day, count) = await _svc.GetBusiestDayAsync();

        // Assert
        Assert.Equal(DayOfWeek.Wednesday, day);
        Assert.Equal(3, count);
    }

    // --- Helpers ---

    private static Lesson FakeLesson(int id, DayOfWeek day, int teacherId = 1, int groupId = 1)
    {
        return new Lesson
        {
            Id = id,
            DayOfWeek = day,
            LessonNumber = 1,
            IsOddWeek = true,
            TeacherId = teacherId,
            GroupId = groupId,
            ClassroomId = 1,
            DisciplineId = 1
        };
    }
}
