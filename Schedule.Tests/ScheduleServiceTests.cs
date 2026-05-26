using AutoMapper;
using Microsoft.Extensions.Logging;
using Moq;
using Schedule.BLL.DTO;
using Schedule.BLL.Exceptions;
using Schedule.BLL.Mapping;
using Schedule.BLL.Services;
using Schedule.BLL.Services.Interfaces;
using Schedule.DAL.Entities;
using Schedule.DAL.Repositories.Interfaces;

namespace Schedule.Tests;

public class ScheduleServiceTests
{
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<ILessonRepository> _lessons = new();
    private readonly Mock<ITeacherRepository> _teachers = new();
    private readonly Mock<IRepository<Group>> _groups = new();
    private readonly Mock<IRepository<Classroom>> _classrooms = new();
    private readonly Mock<IRepository<Discipline>> _disciplines = new();
    private readonly IMapper _mapper;
    private readonly ScheduleService _svc;

    public ScheduleServiceTests()
    {
        _uow.Setup(u => u.Lessons).Returns(_lessons.Object);
        _uow.Setup(u => u.Teachers).Returns(_teachers.Object);
        _uow.Setup(u => u.Groups).Returns(_groups.Object);
        _uow.Setup(u => u.Classrooms).Returns(_classrooms.Object);
        _uow.Setup(u => u.Disciplines).Returns(_disciplines.Object);

        _mapper = new MapperConfiguration(
            cfg => cfg.AddProfile<ScheduleMappingProfile>(),
            LoggerFactory.Create(_ => { }))
            .CreateMapper();

        var ctx = new CurrentUserContext();
        ctx.SetUser(new UserDTO { Id = 1, Username = "admin", Email = "admin", Role = BLL.DTO.UserRole.Administrator });

        _svc = new ScheduleService(_uow.Object, _mapper, ctx);
    }

    [Fact]
    public async Task GetByIdAsync_NotFound_Throws()
    {
        _lessons.Setup(r => r.GetByIdAsync(1)).ReturnsAsync((Lesson?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _svc.GetByIdAsync(1));
    }

    [Fact]
    public async Task GetByIdAsync_Found_ReturnsDto()
    {
        _lessons.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(FakeLesson(1));

        var result = await _svc.GetByIdAsync(1);

        Assert.Equal(1, result.Id);
    }

    [Fact]
    public async Task GetScheduleAsync_FilterByGroup_ReturnsFiltered()
    {
        _lessons.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Lesson>
        {
            FakeLesson(1, groupId: 10),
            FakeLesson(2, groupId: 20),
        });

        var result = await _svc.GetScheduleAsync(new FilterDTO { GroupId = 10 });

        Assert.Single(result);
    }

    [Fact]
    public async Task AddLessonAsync_InvalidNumber_ThrowsValidation()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _svc.AddLessonAsync(FakeDto(lessonNumber: 0)));
    }

    [Fact]
    public async Task AddLessonAsync_TeacherMissing_ThrowsNotFound()
    {
        var dto = FakeDto();

        _teachers.Setup(r => r.GetByIdAsync(dto.TeacherId))
            .ReturnsAsync((Teacher?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _svc.AddLessonAsync(dto));
    }

    [Fact]
    public async Task AddLessonAsync_Conflict_ThrowsConflict()
    {
        var dto = FakeDto();

        SetupEntities(dto);

        _lessons.Setup(r => r.GetByDayAsync(dto.DayOfWeek))
            .ReturnsAsync(new List<Lesson>
            {
                FakeLesson(99, teacherId: dto.TeacherId)
            });

        await Assert.ThrowsAsync<ConflictException>(() => _svc.AddLessonAsync(dto));
    }

    [Fact]
    public async Task AddLessonAsync_Valid_SavesAndReturns()
    {
        var dto = FakeDto();

        SetupEntities(dto);

        _lessons.Setup(r => r.GetByDayAsync(dto.DayOfWeek))
            .ReturnsAsync(new List<Lesson>());

        _lessons.Setup(r => r.AddAsync(It.IsAny<Lesson>()))
            .Returns(Task.CompletedTask);

        _uow.Setup(u => u.SaveAsync()).ReturnsAsync(1);

        _lessons.Setup(r => r.GetByIdAsync(It.IsAny<int>()))
            .ReturnsAsync(FakeLesson(1));

        var result = await _svc.AddLessonAsync(dto);

        Assert.NotNull(result);

        _uow.Verify(u => u.SaveAsync(), Times.Once);
    }

    [Fact]
    public async Task DeleteLessonAsync_NotFound_Throws()
    {
        _lessons.Setup(r => r.GetByIdAsync(5))
            .ReturnsAsync((Lesson?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _svc.DeleteLessonAsync(5));
    }

    [Fact]
    public async Task DeleteLessonAsync_Valid_DeletesAndSaves()
    {
        var lesson = FakeLesson(1);

        _lessons.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(lesson);

        _uow.Setup(u => u.SaveAsync()).ReturnsAsync(1);

        await _svc.DeleteLessonAsync(1);

        _lessons.Verify(r => r.Delete(lesson), Times.Once);
        _uow.Verify(u => u.SaveAsync(), Times.Once);
    }

    // --- helpers ---

    private static Lesson FakeLesson(int id, int groupId = 1, int teacherId = 1)
    {
        return new Lesson
        {
            Id = id,
            DayOfWeek = DayOfWeek.Monday,
            LessonNumber = 1,
            IsOddWeek = true,
            GroupId = groupId,
            TeacherId = teacherId,
            ClassroomId = 1,
            DisciplineId = 1,

            Teacher = new Teacher
            {
                FirstName = "А",
                LastName = "Б",
                Patronymic = null,
                Department = new Department
                {
                    Name = "Каф"
                }
            },

            Group = new Group
            {
                Name = "ІП-11",
                Department = new Department
                {
                    Name = "Каф"
                }
            },

            Classroom = new Classroom
            {
                Number = "101",
                Building = "1"
            },

            Discipline = new Discipline
            {
                Name = "Матан"
            }
        };
    }

    private static CreateLessonDTO FakeDto(int lessonNumber = 1)
    {
        return new CreateLessonDTO
        {
            DayOfWeek = DayOfWeek.Monday,
            LessonNumber = lessonNumber,
            IsOddWeek = true,
            TeacherId = 1,
            GroupId = 1,
            ClassroomId = 1,
            DisciplineId = 1
        };
    }

    private void SetupEntities(CreateLessonDTO dto)
    {
        _teachers.Setup(r => r.GetByIdAsync(dto.TeacherId))
            .ReturnsAsync(new Teacher { Id = dto.TeacherId });

        _groups.Setup(r => r.GetByIdAsync(dto.GroupId))
            .ReturnsAsync(new Group { Id = dto.GroupId });

        _classrooms.Setup(r => r.GetByIdAsync(dto.ClassroomId))
            .ReturnsAsync(new Classroom { Id = dto.ClassroomId });

        _disciplines.Setup(r => r.GetByIdAsync(dto.DisciplineId))
            .ReturnsAsync(new Discipline { Id = dto.DisciplineId });
    }
}
