using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Schedule.BLL.DTO;
using Schedule.BLL.Mapping;
using Schedule.BLL.Services;
using Schedule.BLL.Services.Interfaces;
using Schedule.DAL.Context;
using Microsoft.Extensions.Logging;
using Schedule.DAL.Repositories;
using Schedule.DAL.Repositories.Interfaces;
using Dal = Schedule.DAL.Entities;

// ── Database ──
// --db  → SQLite файлова БД (дані зберігаються між запусками)
// без прапорця → InMemory з тестовими даними
var usePersistent = args.Contains("--db");

var dbOptions = new DbContextOptionsBuilder<ScheduleContext>();
if (usePersistent)
    dbOptions.UseSqlite("Data Source=schedule.db");
else
    dbOptions.UseInMemoryDatabase("ScheduleConsoleDemo");

using var context = new ScheduleContext(dbOptions.Options);
if (usePersistent)
    context.Database.EnsureCreated();
else
    SeedData(context);

// ── Services ──
IUnitOfWork uow = new UnitOfWork(context);
IMapper mapper = new MapperConfiguration(
    cfg => cfg.AddProfile<ScheduleMappingProfile>(),
    LoggerFactory.Create(_ => { }))
    .CreateMapper();
var jwtSettings = Options.Create(new JwtSettings
{
    Secret = "SuperSecretConsoleTestKey_AtLeast32Chars!!",
    ExpiryMinutes = 60,
    Issuer = "Schedule.Console",
    Audience = "Console.User"
});

IUserService userService = new UserService(uow, mapper, jwtSettings);
IStatisticsService statsService = new StatisticsService(uow);

string? savedToken = null;

// ── Menu loop ──
while (true)
{
    Console.WriteLine();
    Console.WriteLine("╔══════════════════════════════════════╗");
    Console.WriteLine("║       Electronic Schedule Demo       ║");
    Console.WriteLine("╠══════════════════════════════════════╣");
    Console.WriteLine("║  1. Register user                    ║");
    Console.WriteLine("║  2. Login                            ║");
    Console.WriteLine("║  3. Get user by ID                   ║");
    Console.WriteLine("║  4. Get all users                    ║");
    Console.WriteLine("║  5. Change user role                 ║");
    Console.WriteLine("║  6. Delete user                      ║");
    Console.WriteLine("║  7. Validate saved token             ║");
    Console.WriteLine("║  8. Statistics — Overall             ║");
    Console.WriteLine("║  9. Statistics — By department       ║");
    Console.WriteLine("║ 10. Statistics — Teacher load        ║");
    Console.WriteLine("║ 11. Statistics — Group load          ║");
    Console.WriteLine("║  0. Exit                             ║");
    Console.WriteLine("╚══════════════════════════════════════╝");
    Console.Write("Choice: ");

    var choice = Console.ReadLine()?.Trim();
    Console.WriteLine();

    try
    {
        switch (choice)
        {
            case "1": await DoRegister(userService); break;
            case "2": savedToken = await DoLogin(userService); break;
            case "3": await DoGetById(userService); break;
            case "4": await DoGetAll(userService); break;
            case "5": await DoChangeRole(userService); break;
            case "6": await DoDelete(userService); break;
            case "7": DoValidateToken(userService, savedToken); break;
            case "8": await DoOverall(statsService); break;
            case "9": await DoByDepartment(statsService); break;
            case "10": await DoTeacherLoad(statsService); break;
            case "11": await DoGroupLoad(statsService); break;
            case "0": Console.WriteLine("Bye!"); return;
            default: Console.WriteLine("Unknown option."); break;
        }
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"  ERROR [{ex.GetType().Name}]: {ex.Message}");
        Console.ResetColor();
    }
}

// ─────────── Handlers ───────────

static async Task DoRegister(IUserService svc)
{
    Console.Write("  Username: "); var name = Console.ReadLine()!;
    Console.Write("  Email: "); var email = Console.ReadLine()!;
    Console.Write("  Password: "); var pass = Console.ReadLine()!;
    Console.Write("  Role (Administrator/Editor/Teacher/Student): "); var roleStr = Console.ReadLine()!;
    Enum.TryParse<UserRole>(roleStr, true, out var role);

    var result = await svc.RegisterAsync(new RegisterDTO
    {
        Username = name, Email = email, Password = pass, Role = role
    });
    PrintUser(result);
}

static async Task<string?> DoLogin(IUserService svc)
{
    Console.Write("  Email: "); var email = Console.ReadLine()!;
    Console.Write("  Password: "); var pass = Console.ReadLine()!;

    var token = await svc.LoginAsync(new LoginDTO { Email = email, Password = pass });

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"  Token saved! Expires: {token.Expiry:yyyy-MM-dd HH:mm:ss}");
    Console.WriteLine($"  JWT: {token.Token[..60]}...");
    Console.ResetColor();
    return token.Token;
}

static async Task DoGetById(IUserService svc)
{
    Console.Write("  User ID: "); var id = int.Parse(Console.ReadLine()!);
    var user = await svc.GetByIdAsync(id);
    if (user == null) Console.WriteLine("  Not found.");
    else PrintUser(user);
}

static async Task DoGetAll(IUserService svc)
{
    var users = await svc.GetAllAsync();
    foreach (var u in users) PrintUser(u);
    Console.WriteLine($"  Total: {users.Count()}");
}

static async Task DoChangeRole(IUserService svc)
{
    Console.Write("  User ID: "); var id = int.Parse(Console.ReadLine()!);
    Console.Write("  New role (Administrator/Editor/Teacher/Student): "); var roleStr = Console.ReadLine()!;
    Enum.TryParse<UserRole>(roleStr, true, out var role);

    var result = await svc.ChangeRoleAsync(id, role);
    Console.WriteLine($"  Updated:");
    PrintUser(result);
}

static async Task DoDelete(IUserService svc)
{
    Console.Write("  User ID: "); var id = int.Parse(Console.ReadLine()!);
    await svc.DeleteAsync(id);
    Console.WriteLine("  Deleted.");
}

static void DoValidateToken(IUserService svc, string? token)
{
    if (string.IsNullOrEmpty(token))
    {
        Console.WriteLine("  No saved token. Login first.");
        return;
    }
    var user = svc.ValidateToken(token);
    if (user == null) Console.WriteLine("  Token invalid / expired.");
    else { Console.WriteLine("  Token valid:"); PrintUser(user); }
}

static async Task DoOverall(IStatisticsService svc)
{
    var s = await svc.GetOverallAsync();
    PrintStats(s);
}

static async Task DoByDepartment(IStatisticsService svc)
{
    Console.Write("  Department ID: "); var id = int.Parse(Console.ReadLine()!);
    PrintStats(await svc.GetByDepartmentAsync(id));
}

static async Task DoTeacherLoad(IStatisticsService svc)
{
    Console.Write("  Teacher ID: "); var id = int.Parse(Console.ReadLine()!);
    PrintStats(await svc.GetTeacherLoadAsync(id));
}

static async Task DoGroupLoad(IStatisticsService svc)
{
    Console.Write("  Group ID: "); var id = int.Parse(Console.ReadLine()!);
    PrintStats(await svc.GetGroupLoadAsync(id));
}

// ─────────── Print helpers ───────────

static void PrintUser(UserDTO u)
{
    Console.WriteLine($"  [ID:{u.Id}] {u.Username} | {u.Email} | Role: {u.Role}");
}

static void PrintStats(StatisticsDTO s)
{
    Console.WriteLine($"  Total lessons: {s.TotalLessons}");
    if (!string.IsNullOrEmpty(s.SubjectName))
        Console.WriteLine($"  Subject: {s.SubjectName}");
    if (s.LessonsByDay.Count > 0)
    {
        Console.WriteLine("  By day:");
        foreach (var kv in s.LessonsByDay)
            Console.WriteLine($"    {kv.Key}: {kv.Value}");
    }
    if (s.LessonsByDiscipline.Count > 0)
    {
        Console.WriteLine("  By discipline:");
        foreach (var kv in s.LessonsByDiscipline)
            Console.WriteLine($"    {kv.Key}: {kv.Value}");
    }
}

// ─────────── Seed demo data ───────────

static void SeedData(ScheduleContext ctx)
{
    var dept1 = new Dal.Department { Id = 1, Name = "Комп'ютерних наук" };
    var dept2 = new Dal.Department { Id = 2, Name = "Математики" };
    ctx.Departments.AddRange(dept1, dept2);

    var teacher1 = new Dal.Teacher { Id = 1, FirstName = "Іван", LastName = "Петренко", Patronymic = "Олексійович", Email = "petrenkoio@univ.ua", DepartmentId = 1 };
    var teacher2 = new Dal.Teacher { Id = 2, FirstName = "Марія", LastName = "Шевченко", Patronymic = "Василівна", Email = "shevchenko@univ.ua", DepartmentId = 2 };
    ctx.Teachers.AddRange(teacher1, teacher2);

    var group1 = new Dal.Group { Id = 1, Name = "КН-21", DepartmentId = 1 };
    var group2 = new Dal.Group { Id = 2, Name = "МТ-11", DepartmentId = 2 };
    ctx.Groups.AddRange(group1, group2);

    var disc1 = new Dal.Discipline { Id = 1, Name = "Програмування" };
    var disc2 = new Dal.Discipline { Id = 2, Name = "Лінійна алгебра" };
    var disc3 = new Dal.Discipline { Id = 3, Name = "Бази даних" };
    ctx.Disciplines.AddRange(disc1, disc2, disc3);

    var room1 = new Dal.Classroom { Id = 1, Number = "301", Building = "Корпус А", Capacity = 30 };
    var room2 = new Dal.Classroom { Id = 2, Number = "105", Building = "Корпус Б", Capacity = 50 };
    ctx.Classrooms.AddRange(room1, room2);

    ctx.Lessons.AddRange(
        new Dal.Lesson { Id = 1, DayOfWeek = DayOfWeek.Monday,    LessonNumber = 1, IsOddWeek = true,  DisciplineId = 1, TeacherId = 1, GroupId = 1, ClassroomId = 1 },
        new Dal.Lesson { Id = 2, DayOfWeek = DayOfWeek.Monday,    LessonNumber = 2, IsOddWeek = true,  DisciplineId = 3, TeacherId = 1, GroupId = 1, ClassroomId = 1 },
        new Dal.Lesson { Id = 3, DayOfWeek = DayOfWeek.Tuesday,   LessonNumber = 1, IsOddWeek = false, DisciplineId = 1, TeacherId = 1, GroupId = 1, ClassroomId = 2 },
        new Dal.Lesson { Id = 4, DayOfWeek = DayOfWeek.Wednesday, LessonNumber = 1, IsOddWeek = true,  DisciplineId = 2, TeacherId = 2, GroupId = 2, ClassroomId = 2 },
        new Dal.Lesson { Id = 5, DayOfWeek = DayOfWeek.Wednesday, LessonNumber = 2, IsOddWeek = true,  DisciplineId = 2, TeacherId = 2, GroupId = 2, ClassroomId = 2 },
        new Dal.Lesson { Id = 6, DayOfWeek = DayOfWeek.Thursday,  LessonNumber = 1, IsOddWeek = false, DisciplineId = 2, TeacherId = 2, GroupId = 1, ClassroomId = 1 }
    );

    ctx.SaveChanges();
}
