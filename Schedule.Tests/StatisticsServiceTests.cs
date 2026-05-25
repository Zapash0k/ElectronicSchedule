using Moq;
using Schedule.BLL.Exceptions;
using Schedule.BLL.Services;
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

        _svc = new StatisticsService(_uow.Object);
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

    // --- GetByDepartment ---

    [Fact]
    public async Task GetByDepartmentAsync_DepartmentNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _departments.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Department?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => _svc.GetByDepartmentAsync(99));
    }

    [Fact]
    public async Task GetByDepartmentAsync_Found_ReturnsOnlyDepartmentLessons()
    {
        // Arrange
        _departments.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(new Department { Id = 1, Name = "CS" });

        _teachers.Setup(r => r.GetByDepartmentAsync(1))
            .ReturnsAsync(new List<Teacher> { new Teacher { Id = 10 } });

        _lessons.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Lesson>
        {
            FakeLesson(1, DayOfWeek.Monday, teacherId: 10),
            FakeLesson(2, DayOfWeek.Monday, teacherId: 99) // other department — excluded
        });
        _disciplines.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Discipline>());

        // Act
        var result = await _svc.GetByDepartmentAsync(1);

        // Assert
        Assert.Equal(1, result.TotalLessons);
    }

    // --- GetTeacherLoad ---

    [Fact]
    public async Task GetTeacherLoadAsync_TeacherNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _teachers.Setup(r => r.GetByIdAsync(5)).ReturnsAsync((Teacher?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => _svc.GetTeacherLoadAsync(5));
    }

    [Fact]
    public async Task GetTeacherLoadAsync_Found_ReturnsTeacherLessons()
    {
        // Arrange
        _teachers.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Teacher { Id = 1 });
        _lessons.Setup(r => r.GetByTeacherAsync(1)).ReturnsAsync(new List<Lesson>
        {
            FakeLesson(1, DayOfWeek.Monday),
            FakeLesson(2, DayOfWeek.Wednesday)
        });
        _disciplines.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Discipline>());

        // Act
        var result = await _svc.GetTeacherLoadAsync(1);

        // Assert
        Assert.Equal(2, result.TotalLessons);
    }

    // --- GetGroupLoad ---

    [Fact]
    public async Task GetGroupLoadAsync_GroupNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _groups.Setup(r => r.GetByIdAsync(5)).ReturnsAsync((Group?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => _svc.GetGroupLoadAsync(5));
    }

    [Fact]
    public async Task GetGroupLoadAsync_Found_ReturnsGroupLessons()
    {
        // Arrange
        _groups.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Group { Id = 1 });
        _lessons.Setup(r => r.GetByGroupAsync(1)).ReturnsAsync(new List<Lesson>
        {
            FakeLesson(1, DayOfWeek.Tuesday),
            FakeLesson(2, DayOfWeek.Thursday),
            FakeLesson(3, DayOfWeek.Friday)
        });
        _disciplines.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Discipline>());

        // Act
        var result = await _svc.GetGroupLoadAsync(1);

        // Assert
        Assert.Equal(3, result.TotalLessons);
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

    private static Lesson FakeLesson(int id, DayOfWeek day, int teacherId = 1)
    {
        return new Lesson
        {
            Id = id,
            DayOfWeek = day,
            LessonNumber = 1,
            IsOddWeek = true,
            TeacherId = teacherId,
            GroupId = 1,
            ClassroomId = 1,
            DisciplineId = 1
        };
    }
}
