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
if (!context.Users.Any())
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

var currentUserContext = new CurrentUserContext();
IUserService userService = new UserService(uow, mapper, jwtSettings);
IStatisticsService statsService = new StatisticsService(uow, currentUserContext);
IScheduleService scheduleService = new ScheduleService(uow, mapper, currentUserContext);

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
    Console.WriteLine("║  9. Statistics — All departments     ║");
    Console.WriteLine("║ 10. Statistics — All teachers        ║");
    Console.WriteLine("║ 11. Statistics — All groups          ║");
    Console.WriteLine("║ 12.Schedule with filter              ║");
    Console.WriteLine("║ 13.Schedule by group                 ║");
    Console.WriteLine("║ 14.Schedule by teacher               ║");
    Console.WriteLine("║ 15.Lesson by ID                      ║");
    Console.WriteLine("║ 16.Add lesson                        ║");
    Console.WriteLine("║ 17.Update lesson                     ║");
    Console.WriteLine("║ 18.Delete lesson                     ║");
    Console.WriteLine("║ 19.All teachers                      ║");
    Console.WriteLine("║ 20.All groups                        ║");
    Console.WriteLine("║ 21.All classrooms                    ║");
    Console.WriteLine("║ 22.All disciplines                   ║");
    Console.WriteLine("║ 23.All departments                   ║");
    Console.WriteLine("║ 24.Add group                         ║");
    Console.WriteLine("║ 25.Add classroom                     ║");
    Console.WriteLine("║ 26.Add discipline                    ║");
    Console.WriteLine("║ 27.Add department                    ║");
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
            case "2": savedToken = await DoLogin(userService, currentUserContext); break;
            case "3": await DoGetById(userService); break;
            case "4": await DoGetAll(userService); break;
            case "5": await DoChangeRole(userService); break;
            case "6": await DoDelete(userService); break;
            case "7": DoValidateToken(userService, savedToken); break;
            case "8": await DoOverall(statsService); break;
            case "9": await DoByDepartment(statsService); break;
            case "10": await DoTeacherLoad(statsService); break;
            case "11": await DoGroupLoad(statsService); break;
            case "12": await DoGetSchedule(scheduleService); break;
            case "13": await DoGetByGroup(scheduleService); break;
            case "14": await DoGetByTeacher(scheduleService); break;
            case "15": await DoGetLessonById(scheduleService); break;
            case "16": await DoAddLesson(scheduleService); break;
            case "17": await DoUpdateLesson(scheduleService); break;
            case "18": await DoDeleteLesson(scheduleService); break;
            case "19": await DoGetTeachers(scheduleService); break;
            case "20": await DoGetGroups(scheduleService); break;
            case "21": await DoGetClassrooms(scheduleService); break;
            case "22": await DoGetDisciplines(scheduleService); break;
            case "23": await DoGetDepartments(scheduleService); break;
            case "24": await DoAddGroup(scheduleService); break;
            case "25": await DoAddClassroom(scheduleService); break;
            case "26": await DoAddDiscipline(scheduleService); break;
            case "27": await DoAddDepartment(scheduleService); break;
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
        Username = name,
        Email = email,
        Password = pass,
        Role = role
    });
    PrintUser(result);
}

static async Task<string?> DoLogin(IUserService svc, ICurrentUserContext ctx)
{
    Console.Write("  Email: "); var email = Console.ReadLine()!;
    Console.Write("  Password: "); var pass = Console.ReadLine()!;

    var token = await svc.LoginAsync(new LoginDTO { Email = email, Password = pass });

    // Set current user context from the token
    var user = svc.ValidateToken(token.Token);
    if (user != null)
        ctx.SetUser(user);

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"  Logged in as: {user?.Username} ({user?.Role})");
    Console.WriteLine($"  Token saved! Expires: {token.Expiry:yyyy-MM-dd HH:mm:ss}");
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
    var list = await svc.GetAllDepartmentsAsync();
    foreach (var item in list) PrintNamedStats(item);
}

static async Task DoTeacherLoad(IStatisticsService svc)
{
    var list = await svc.GetAllTeachersAsync();
    foreach (var item in list) PrintNamedStats(item);
}

static async Task DoGroupLoad(IStatisticsService svc)
{
    var list = await svc.GetAllGroupsAsync();
    foreach (var item in list) PrintNamedStats(item);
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

static void PrintNamedStats(NamedStatisticsDTO s)
{
    Console.WriteLine($"  [{s.Id}] {s.Name} — {s.TotalLessons} lessons");
    if (s.LessonsByDay.Count > 0)
    {
        Console.WriteLine("    By day:");
        foreach (var kv in s.LessonsByDay)
            Console.WriteLine($"      {kv.Key}: {kv.Value}");
    }
}


// ─────────── Schedule methods───────────
// ======== Show of the schedule ========
static async Task DoGetSchedule(IScheduleService svc)
{
    Console.WriteLine("  Введіть фільтри (Enter — пропустити):");
    Console.Write("  ID групи: "); var gStr = Console.ReadLine();
    Console.Write("  ID викладача: "); var tStr = Console.ReadLine();
    Console.Write("  ID аудиторії: "); var cStr = Console.ReadLine();
    Console.Write("  ID дисципліни: "); var dStr = Console.ReadLine();
    Console.Write("  ID кафедри: "); var depStr = Console.ReadLine();
    Console.Write("  День (0=Нд,1=Пн…6=Сб, або Enter): "); var dayStr = Console.ReadLine();
    Console.Write("  Тиждень (odd/even, або Enter): "); var wStr = Console.ReadLine();

    var filter = new FilterDTO
    {
        GroupId = string.IsNullOrWhiteSpace(gStr) ? null : int.Parse(gStr),
        TeacherId = string.IsNullOrWhiteSpace(tStr) ? null : int.Parse(tStr),
        ClassroomId = string.IsNullOrWhiteSpace(cStr) ? null : int.Parse(cStr),
        DisciplineId = string.IsNullOrWhiteSpace(dStr) ? null : int.Parse(dStr),
        DepartmentId = string.IsNullOrWhiteSpace(depStr) ? null : int.Parse(depStr),
        DayOfWeek = string.IsNullOrWhiteSpace(dayStr) ? null
                        : (DayOfWeek)int.Parse(dayStr),
        IsOddWeek = string.IsNullOrWhiteSpace(wStr) ? null
                        : wStr.Trim().ToLower() == "odd"
    };

    var lessons = (await svc.GetScheduleAsync(filter)).ToList();
    PrintLessonsTable(lessons);
}

static async Task DoGetByGroup(IScheduleService svc)
{
    Console.Write("  ID групи: "); var id = int.Parse(Console.ReadLine()!);
    PrintLessonsTable((await svc.GetByGroupAsync(id)).ToList());
}

static async Task DoGetByTeacher(IScheduleService svc)
{
    Console.Write("  ID викладача: "); var id = int.Parse(Console.ReadLine()!);
    PrintLessonsTable((await svc.GetByTeacherAsync(id)).ToList());
}

static async Task DoGetLessonById(IScheduleService svc)
{
    Console.Write("  ID заняття: "); var id = int.Parse(Console.ReadLine()!);
    PrintLesson(await svc.GetByIdAsync(id));
}

// ======== Editing of Schedule ========
static CreateLessonDTO ReadLessonInput()
{
    Console.WriteLine("  ─── Введіть дані заняття ───");
    Console.Write("  День (0=Нд,1=Пн,2=Вт,3=Ср,4=Чт,5=Пт,6=Сб): ");
    var day = (DayOfWeek)int.Parse(Console.ReadLine()!);

    Console.Write("  Номер пари (1–8): ");
    var num = int.Parse(Console.ReadLine()!);

    Console.Write("  Парний тиждень? (true/false): ");
    var isEven = bool.Parse(Console.ReadLine()!);

    Console.Write("  ID дисципліни: "); var discId = int.Parse(Console.ReadLine()!);
    Console.Write("  ID викладача: "); var teachId = int.Parse(Console.ReadLine()!);
    Console.Write("  ID групи: "); var groupId = int.Parse(Console.ReadLine()!);
    Console.Write("  ID аудиторії: "); var roomId = int.Parse(Console.ReadLine()!);

    return new CreateLessonDTO
    {
        DayOfWeek = day,
        LessonNumber = num,
        IsOddWeek = !isEven,   // IsOddWeek=true означає непарний
        DisciplineId = discId,
        TeacherId = teachId,
        GroupId = groupId,
        ClassroomId = roomId
    };
}

static async Task DoAddLesson(IScheduleService svc)
{
    var dto = ReadLessonInput();
    var created = await svc.AddLessonAsync(dto);
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"  Заняття створено (ID: {created.Id})");
    Console.ResetColor();
    PrintLesson(created);
}

static async Task DoUpdateLesson(IScheduleService svc)
{
    Console.Write("  ID заняття для оновлення: ");
    var id = int.Parse(Console.ReadLine()!);
    var dto = ReadLessonInput();
    var updated = await svc.UpdateLessonAsync(id, dto);
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("  Заняття оновлено:");
    Console.ResetColor();
    PrintLesson(updated);
}

static async Task DoDeleteLesson(IScheduleService svc)
{
    Console.Write("  ID заняття для видалення: ");
    var id = int.Parse(Console.ReadLine()!);
    await svc.DeleteLessonAsync(id);
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("  Заняття видалено.");
    Console.ResetColor();
}

// ======== Getting of schedules ========
static async Task DoGetTeachers(IScheduleService svc)
{
    var list = (await svc.GetAllTeachersAsync()).ToList();
    if (list.Count == 0) { Console.WriteLine("  Викладачів не знайдено."); return; }
    Console.WriteLine($"  {"ID",-4} {"Прізвище",-15} {"Ім'я",-12} {"Email",-30} {"Кафедра",-20}");
    Console.WriteLine(new string('─', 85));
    foreach (var t in list)
        Console.WriteLine($"  {t.Id,-4} {t.LastName,-15} {t.FirstName,-12} {t.Email,-30} {t.DepartmentName}");
    Console.WriteLine($"\n  Всього: {list.Count}");
}

static async Task DoGetGroups(IScheduleService svc)
{
    var list = (await svc.GetAllGroupsAsync()).ToList();
    if (list.Count == 0) { Console.WriteLine("  Груп не знайдено."); return; }
    Console.WriteLine($"  {"ID",-4} {"Назва",-15} {"Кафедра",-25}");
    Console.WriteLine(new string('─', 48));
    foreach (var g in list)
        Console.WriteLine($"  {g.Id,-4} {g.Name,-15} {g.DepartmentName}");
    Console.WriteLine($"\n  Всього: {list.Count}");
}

static async Task DoGetClassrooms(IScheduleService svc)
{
    var list = (await svc.GetAllClassroomsAsync()).ToList();
    if (list.Count == 0) { Console.WriteLine("  Аудиторій не знайдено."); return; }
    Console.WriteLine($"  {"ID",-4} {"Номер",-10} {"Корпус",-20} {"Місць",-6}");
    Console.WriteLine(new string('─', 44));
    foreach (var c in list)
        Console.WriteLine($"  {c.Id,-4} {c.Number,-10} {c.Building,-20} {c.Capacity}");
    Console.WriteLine($"\n  Всього: {list.Count}");
}

static async Task DoGetDisciplines(IScheduleService svc)
{
    var list = (await svc.GetAllDisciplinesAsync()).ToList();
    if (list.Count == 0) { Console.WriteLine("  Дисциплін не знайдено."); return; }
    foreach (var d in list)
        Console.WriteLine($"  [{d.Id}] {d.Name}");
}

static async Task DoGetDepartments(IScheduleService svc)
{
    var list = (await svc.GetAllDepartmentsAsync()).ToList();
    if (list.Count == 0) { Console.WriteLine("  Кафедр не знайдено."); return; }
    foreach (var d in list)
        Console.WriteLine($"  [{d.Id}] {d.Name}");
}

// ======== adding things to the schedules ========
static async Task DoAddGroup(IScheduleService svc)
{
    Console.Write("  Назва групи: "); var name = Console.ReadLine()!;
    Console.Write("  ID кафедри: "); var depId = int.Parse(Console.ReadLine()!);
    var g = await svc.AddGroupAsync(new CreateGroupDTO { Name = name, DepartmentId = depId });
    Console.WriteLine($"  Групу створено: [{g.Id}] {g.Name} ({g.DepartmentName})");
}

static async Task DoAddClassroom(IScheduleService svc)
{
    Console.Write("  Номер аудиторії: "); var num = Console.ReadLine()!;
    Console.Write("  Корпус: "); var bld = Console.ReadLine()!;
    Console.Write("  Місткість: "); var cap = int.Parse(Console.ReadLine()!);
    var c = await svc.AddClassroomAsync(
        new CreateClassroomDTO { Number = num, Building = bld, Capacity = cap });
    Console.WriteLine($"  Аудиторію створено: [{c.Id}] {c.Number}, {c.Building} ({c.Capacity} місць)");
}

static async Task DoAddDiscipline(IScheduleService svc)
{
    Console.Write("  Назва дисципліни: "); var name = Console.ReadLine()!;
    var d = await svc.AddDisciplineAsync(new CreateDisciplineDTO { Name = name });
    Console.WriteLine($"  Дисципліну створено: [{d.Id}] {d.Name}");
}

static async Task DoAddDepartment(IScheduleService svc)
{
    Console.Write("  Назва кафедри: "); var name = Console.ReadLine()!;
    var d = await svc.AddDepartmentAsync(new CreateDepartmentDTO { Name = name });
    Console.WriteLine($"  Кафедру створено: [{d.Id}] {d.Name}");
}

// ======== Print of schedules ========
static string FormatDay(DayOfWeek d)
{
    string[] names = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
    return names[(int)d];
}

static void PrintLesson(LessonDTO l)
{
    var week = l.IsOddWeek ? "непарний" : "парний";
    Console.WriteLine($"  ┌─ Заняття #{l.Id} ─────────────────────");
    Console.WriteLine($"  │  День: {FormatDay(l.DayOfWeek),-4}  Пара: {l.LessonNumber}  Тиждень: {week}");
    Console.WriteLine($"  │  Дисципліна : {l.DisciplineName}");
    Console.WriteLine($"  │  Викладач   : {l.TeacherFullName}");
    Console.WriteLine($"  │  Група      : {l.GroupName}");
    Console.WriteLine($"  │  Аудиторія  : {l.ClassroomNumber}, {l.ClassroomBuilding}");
    Console.WriteLine($"  └───────────────────────────────────");
}

static void PrintLessonsTable(List<LessonDTO> lessons)
{
    if (lessons.Count == 0)
    {
        Console.WriteLine("  Занять не знайдено.");
        return;
    }

    var grouped = lessons
        .GroupBy(l => l.DayOfWeek)
        .OrderBy(g => g.Key);

    foreach (var day in grouped)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n  ══ {FormatDay(day.Key)} ══");
        Console.ResetColor();
        Console.WriteLine($"  {"ID",-4} {"П",-3} {"Тиждень",-10} {"Дисципліна",-22} {"Викладач",-20} {"Гр.",-7} {"Ауд."}");
        Console.WriteLine(new string('─', 85));
        foreach (var l in day.OrderBy(x => x.IsOddWeek ? 0 : 1).ThenBy(x => x.LessonNumber))
        {
            var week = l.IsOddWeek ? "непарний" : "парний  ";
            Console.WriteLine(
                $"  {l.Id,-4} {l.LessonNumber,-3} {week,-10} {l.DisciplineName,-22} " +
                $"{l.TeacherFullName,-20} {l.GroupName,-7} {l.ClassroomNumber}/{l.ClassroomBuilding}");
        }
    }
    Console.WriteLine($"\n  Всього: {lessons.Count}");
}

// ─────────── Seed demo data ───────────

static void SeedData(ScheduleContext ctx)
{
    var hash = BCrypt.Net.BCrypt.HashPassword("password");

    // ── Users: 2 per role ──
    ctx.Users.AddRange(
        new Dal.User { Id = 1,  Username = "admin1",      Email = "admin1",      PasswordHash = hash, Role = Dal.UserRole.Administrator },
        new Dal.User { Id = 2,  Username = "admin2",      Email = "admin2",      PasswordHash = hash, Role = Dal.UserRole.Administrator },
        new Dal.User { Id = 3,  Username = "editor1",     Email = "editor1",     PasswordHash = hash, Role = Dal.UserRole.Editor },
        new Dal.User { Id = 4,  Username = "editor2",     Email = "editor2",     PasswordHash = hash, Role = Dal.UserRole.Editor },
        new Dal.User { Id = 5,  Username = "management1", Email = "management1", PasswordHash = hash, Role = Dal.UserRole.ManagementStaff },
        new Dal.User { Id = 6,  Username = "management2", Email = "management2", PasswordHash = hash, Role = Dal.UserRole.ManagementStaff },
        new Dal.User { Id = 7,  Username = "teacher1",    Email = "teacher1",    PasswordHash = hash, Role = Dal.UserRole.Teacher },
        new Dal.User { Id = 8,  Username = "teacher2",    Email = "teacher2",    PasswordHash = hash, Role = Dal.UserRole.Teacher },
        new Dal.User { Id = 9,  Username = "student1",    Email = "student1",    PasswordHash = hash, Role = Dal.UserRole.Student },
        new Dal.User { Id = 10, Username = "student2",    Email = "student2",    PasswordHash = hash, Role = Dal.UserRole.Student }
    );

    // ── Departments ──
    var dept1 = new Dal.Department { Id = 1, Name = "Комп'ютерних наук" };
    var dept2 = new Dal.Department { Id = 2, Name = "Математики" };
    var dept3 = new Dal.Department { Id = 3, Name = "Фізики" };
    ctx.Departments.AddRange(dept1, dept2, dept3);

    // ── Teachers (linked to teacher users) ──
    var teacher1 = new Dal.Teacher { Id = 1, FirstName = "Іван",  LastName = "Петренко",  Patronymic = "Олексійович", Email = "teacher1", DepartmentId = 1, UserId = 7 };
    var teacher2 = new Dal.Teacher { Id = 2, FirstName = "Марія", LastName = "Шевченко",  Patronymic = "Василівна",   Email = "teacher2", DepartmentId = 2, UserId = 8 };
    var teacher3 = new Dal.Teacher { Id = 3, FirstName = "Олег",  LastName = "Коваленко", Patronymic = "Ігорович",    Email = "kovalenko@univ.ua", DepartmentId = 1 };
    ctx.Teachers.AddRange(teacher1, teacher2, teacher3);

    // ── Groups ──
    var group1 = new Dal.Group { Id = 1, Name = "КН-21", DepartmentId = 1 };
    var group2 = new Dal.Group { Id = 2, Name = "МТ-11", DepartmentId = 2 };
    ctx.Groups.AddRange(group1, group2);

    // ── Disciplines ──
    var disc1 = new Dal.Discipline { Id = 1, Name = "Програмування" };
    var disc2 = new Dal.Discipline { Id = 2, Name = "Лінійна алгебра" };
    var disc3 = new Dal.Discipline { Id = 3, Name = "Бази даних" };
    var disc4 = new Dal.Discipline { Id = 4, Name = "Операційні системи" };
    ctx.Disciplines.AddRange(disc1, disc2, disc3, disc4);

    // ── Classrooms ──
    var room1 = new Dal.Classroom { Id = 1, Number = "301", Building = "Корпус А", Capacity = 30 };
    var room2 = new Dal.Classroom { Id = 2, Number = "105", Building = "Корпус Б", Capacity = 50 };
    var room3 = new Dal.Classroom { Id = 3, Number = "210", Building = "Корпус А", Capacity = 25 };
    ctx.Classrooms.AddRange(room1, room2, room3);

    // ── Lessons ──
    ctx.Lessons.AddRange(
        new Dal.Lesson { Id = 1,  DayOfWeek = DayOfWeek.Monday,    LessonNumber = 1, IsOddWeek = true,  DisciplineId = 1, TeacherId = 1, GroupId = 1, ClassroomId = 1 },
        new Dal.Lesson { Id = 2,  DayOfWeek = DayOfWeek.Monday,    LessonNumber = 2, IsOddWeek = true,  DisciplineId = 3, TeacherId = 1, GroupId = 1, ClassroomId = 1 },
        new Dal.Lesson { Id = 3,  DayOfWeek = DayOfWeek.Tuesday,   LessonNumber = 1, IsOddWeek = false, DisciplineId = 1, TeacherId = 1, GroupId = 1, ClassroomId = 2 },
        new Dal.Lesson { Id = 4,  DayOfWeek = DayOfWeek.Wednesday, LessonNumber = 1, IsOddWeek = true,  DisciplineId = 2, TeacherId = 2, GroupId = 2, ClassroomId = 2 },
        new Dal.Lesson { Id = 5,  DayOfWeek = DayOfWeek.Wednesday, LessonNumber = 2, IsOddWeek = true,  DisciplineId = 2, TeacherId = 2, GroupId = 2, ClassroomId = 2 },
        new Dal.Lesson { Id = 6,  DayOfWeek = DayOfWeek.Thursday,  LessonNumber = 1, IsOddWeek = false, DisciplineId = 2, TeacherId = 2, GroupId = 1, ClassroomId = 1 },
        new Dal.Lesson { Id = 7,  DayOfWeek = DayOfWeek.Monday,    LessonNumber = 3, IsOddWeek = true,  DisciplineId = 4, TeacherId = 3, GroupId = 1, ClassroomId = 3 },
        new Dal.Lesson { Id = 8,  DayOfWeek = DayOfWeek.Tuesday,   LessonNumber = 2, IsOddWeek = true,  DisciplineId = 4, TeacherId = 3, GroupId = 2, ClassroomId = 3 },
        new Dal.Lesson { Id = 9,  DayOfWeek = DayOfWeek.Friday,    LessonNumber = 1, IsOddWeek = false, DisciplineId = 3, TeacherId = 1, GroupId = 2, ClassroomId = 1 },
        new Dal.Lesson { Id = 10, DayOfWeek = DayOfWeek.Friday,    LessonNumber = 2, IsOddWeek = false, DisciplineId = 1, TeacherId = 3, GroupId = 1, ClassroomId = 2 }
    );

    ctx.SaveChanges();

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("  Seed: 10 users, 3 departments, 3 teachers, 2 groups, 4 disciplines, 3 classrooms, 10 lessons");
    Console.ResetColor();
}