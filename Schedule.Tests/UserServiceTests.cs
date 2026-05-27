using AutoMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Schedule.BLL.DTO;
using Schedule.BLL.Exceptions;
using Schedule.BLL.Mapping;
using Schedule.BLL.Services;
using Schedule.DAL.Repositories.Interfaces;
using Dal = Schedule.DAL.Entities;

namespace Schedule.Tests;

public class UserServiceTests
{
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IRepository<Dal.User>> _users = new();
    private readonly IMapper _mapper;
    private readonly UserService _svc;

    private static readonly JwtSettings TestJwt = new()
    {
        Secret = "SuperSecretTestKeyThatIsAtLeast32Chars!!",
        ExpiryMinutes = 30,
        Issuer = "Test.Issuer",
        Audience = "Test.Audience"
    };

    public UserServiceTests()
    {
        _uow.Setup(u => u.Users).Returns(_users.Object);

        _mapper = new MapperConfiguration(
            cfg => cfg.AddProfile<ScheduleMappingProfile>(),
            LoggerFactory.Create(_ => { }))
            .CreateMapper();

        _svc = new UserService(
            _uow.Object,
            _mapper,
            Options.Create(TestJwt));
    }

    // --- Register ---

    [Fact]
    public async Task Register_EmptyEmail_ThrowsValidation()
    {
        var dto = FakeRegister(email: "");

        await Assert.ThrowsAsync<ValidationException>(() => _svc.RegisterAsync(dto));
    }

    [Fact]
    public async Task Register_EmptyUsername_ThrowsValidation()
    {
        var dto = FakeRegister(username: "");

        await Assert.ThrowsAsync<ValidationException>(() => _svc.RegisterAsync(dto));
    }

    [Fact]
    public async Task Register_ShortPassword_ThrowsValidation()
    {
        var dto = FakeRegister(password: "123");

        await Assert.ThrowsAsync<ValidationException>(() => _svc.RegisterAsync(dto));
    }

    [Fact]
    public async Task Register_DuplicateEmail_ThrowsConflict()
    {
        var dto = FakeRegister();
        SetupUsersInDb(FakeUser(1, dto.Email));

        await Assert.ThrowsAsync<ConflictException>(() => _svc.RegisterAsync(dto));
    }

    [Fact]
    public async Task Register_Valid_SavesAndReturnsDto()
    {
        var dto = FakeRegister();
        SetupUsersInDb();

        _uow.Setup(u => u.SaveAsync()).ReturnsAsync(1);

        var result = await _svc.RegisterAsync(dto);

        Assert.Equal(dto.Email, result.Email);
        Assert.Equal(dto.Username, result.Username);
        Assert.Equal(dto.Role, result.Role);
        _users.Verify(r => r.AddAsync(It.IsAny<Dal.User>()), Times.Once);
        _uow.Verify(u => u.SaveAsync(), Times.Once);
    }

    // --- Login ---

    [Fact]
    public async Task Login_UnknownEmail_ThrowsNotFound()
    {
        SetupUsersInDb();

        await Assert.ThrowsAsync<NotFoundException>(
            () => _svc.LoginAsync(new LoginDTO { Email = "nobody@x.com", Password = "123456" }));
    }

    [Fact]
    public async Task Login_WrongPassword_ThrowsValidation()
    {
        var user = FakeUser(1, "test@x.com", BCrypt.Net.BCrypt.HashPassword("correct"));
        SetupUsersInDb(user);

        await Assert.ThrowsAsync<ValidationException>(
            () => _svc.LoginAsync(new LoginDTO { Email = "test@x.com", Password = "wrong!" }));
    }

    [Fact]
    public async Task Login_Valid_ReturnsToken()
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("password");
        var user = FakeUser(1, "test@x.com", hash);
        SetupUsersInDb(user);

        var result = await _svc.LoginAsync(new LoginDTO { Email = "test@x.com", Password = "password" });

        Assert.False(string.IsNullOrEmpty(result.Token));
        Assert.True(result.Expiry > DateTime.UtcNow);
    }

    // --- GetById ---

    [Fact]
    public async Task GetById_NotFound_ReturnsNull()
    {
        _users.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Dal.User?)null);

        var result = await _svc.GetByIdAsync(99);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetById_Found_ReturnsDto()
    {
        var user = FakeUser(1);
        _users.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(user);

        var result = await _svc.GetByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
    }

    // --- GetAll ---

    [Fact]
    public async Task GetAll_ReturnsMappedList()
    {
        SetupUsersInDb(FakeUser(1), FakeUser(2, "other@x.com"));

        var result = await _svc.GetAllAsync();

        Assert.Equal(2, result.Count());
    }

    // --- Delete ---

    [Fact]
    public async Task Delete_NotFound_ThrowsNotFound()
    {
        _users.Setup(r => r.GetByIdAsync(5)).ReturnsAsync((Dal.User?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _svc.DeleteAsync(5));
    }

    [Fact]
    public async Task Delete_Found_DeletesAndSaves()
    {
        var user = FakeUser(1);
        _users.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(user);
        _uow.Setup(u => u.SaveAsync()).ReturnsAsync(1);

        await _svc.DeleteAsync(1);

        _users.Verify(r => r.Delete(user), Times.Once);
        _uow.Verify(u => u.SaveAsync(), Times.Once);
    }

    // --- ChangeRole ---

    [Fact]
    public async Task ChangeRole_NotFound_ThrowsNotFound()
    {
        _users.Setup(r => r.GetByIdAsync(5)).ReturnsAsync((Dal.User?)null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _svc.ChangeRoleAsync(5, new ChangeRoleDTO { Role = UserRole.Administrator }));
    }

    [Fact]
    public async Task ChangeRole_Valid_UpdatesAndReturns()
    {
        var user = FakeUser(1);
        _users.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(user);
        _uow.Setup(u => u.SaveAsync()).ReturnsAsync(1);

        var result = await _svc.ChangeRoleAsync(1, new ChangeRoleDTO { Role = UserRole.Administrator });

        Assert.Equal(UserRole.Administrator, result.Role);
        _users.Verify(r => r.Update(user), Times.Once);
        _uow.Verify(u => u.SaveAsync(), Times.Once);
    }

    // --- GetByEmail ---

    [Fact]
    public async Task GetByEmail_NotFound_ReturnsNull()
    {
        SetupUsersInDb();

        var result = await _svc.GetByEmailAsync("nobody@x.com");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByEmail_Found_ReturnsDto()
    {
        SetupUsersInDb(FakeUser(1, "test@x.com"));

        var result = await _svc.GetByEmailAsync("test@x.com");

        Assert.NotNull(result);
        Assert.Equal("test@x.com", result.Email);
    }

    [Fact]
    public async Task GetByEmail_CaseInsensitive()
    {
        SetupUsersInDb(FakeUser(1, "Test@X.com"));

        var result = await _svc.GetByEmailAsync("test@x.com");

        Assert.NotNull(result);
    }

    // --- ValidateToken ---

    [Fact]
    public void ValidateToken_ValidToken_ReturnsUser()
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("password");
        var user = FakeUser(1, "test@x.com", hash);
        user.Username = "testuser";
        user.Role = (Dal.UserRole)UserRole.Editor;

        var token = LoginAndGetToken(user);

        var result = _svc.ValidateToken(token);

        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
        Assert.Equal("test@x.com", result.Email);
        Assert.Equal("testuser", result.Username);
        Assert.Equal(UserRole.Editor, result.Role); // BLL.UserRole
    }

    [Fact]
    public void ValidateToken_GarbageString_ReturnsNull()
    {
        var result = _svc.ValidateToken("not.a.jwt");

        Assert.Null(result);
    }

    [Fact]
    public void ValidateToken_ExpiredToken_ReturnsNull()
    {
        var expiredJwt = new JwtSettings
        {
            Secret = TestJwt.Secret,
            ExpiryMinutes = -1,
            Issuer = TestJwt.Issuer,
            Audience = TestJwt.Audience
        };
        var svcExpired = new UserService(
            _uow.Object, _mapper, Options.Create(expiredJwt));

        var user = FakeUser(1, "test@x.com", BCrypt.Net.BCrypt.HashPassword("pw"));
        SetupUsersInDb(user);
        // Generate an already-expired token
        var token = svcExpired.LoginAsync(new LoginDTO { Email = "test@x.com", Password = "pw" })
            .GetAwaiter().GetResult().Token;

        // Validate with the normal service (ClockSkew = Zero)
        var result = _svc.ValidateToken(token);

        Assert.Null(result);
    }

    // --- Helpers ---

    private static Dal.User FakeUser(int id, string email = "user@test.com", string? hash = null)
    {
        return new Dal.User
        {
            Id = id,
            Username = "user" + id,
            Email = email,
            PasswordHash = hash ?? BCrypt.Net.BCrypt.HashPassword("password"),
            Role = (Dal.UserRole)UserRole.Student
        };
    }

    private static RegisterDTO FakeRegister(
        string email = "new@test.com",
        string username = "newuser",
        string password = "password")
    {
        return new RegisterDTO
        {
            Email = email,
            Username = username,
            Password = password,
            Role = UserRole.Student
        };
    }

    private void SetupUsersInDb(params Dal.User[] users)
    {
        _users.Setup(r => r.GetAllAsync())
            .ReturnsAsync(users.ToList());
    }

    private string LoginAndGetToken(Dal.User user)
    {
        SetupUsersInDb(user);
        return _svc.LoginAsync(new LoginDTO { Email = user.Email, Password = "password" })
            .GetAwaiter().GetResult().Token;
    }
}
