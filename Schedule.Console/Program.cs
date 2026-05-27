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

// ── Helpers ──
void PrintHeader()
{
    Console.WriteLine();
    Console.WriteLine("╔════════════════════════════════════════╗");
    Console.WriteLine("║        Electronic Schedule             ║");
    Console.WriteLine("╠════════════════════════════════════════╣");
    if (currentUserContext.IsAuthenticated)
    {
        var u = currentUserContext.CurrentUser!;
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"║  Logged in: {u.Username,-15} ({u.Role})");
        Console.ResetColor();
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("║  Not logged in");
        Console.ResetColor();
    }
    Console.WriteLine("╚════════════════════════════════════════╝");
}

async Task RunSubMenu(string title, (string key, string label, Func<Task> action)[] items)
{
    while (true)
    {
        PrintHeader();
        Console.WriteLine($"  ── {title} ──");
        foreach (var (key, label, _) in items)
            Console.WriteLine($"  {key}. {label}");
        Console.WriteLine("  0. Back");
        Console.Write("Choice: ");

        var sub = Console.ReadLine()?.Trim();
        Console.WriteLine();
        if (sub == "0" || string.IsNullOrEmpty(sub)) return;

        var match = items.FirstOrDefault(i => i.key == sub);
        if (match.action == null) { Console.WriteLine("  Unknown option."); continue; }

        try { await match.action(); }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"  ERROR [{ex.GetType().Name}]: {ex.Message}");
            Console.ResetColor();
        }
    }
}

// ── Main menu loop ──
while (true)
{
    PrintHeader();
    Console.WriteLine("  1. Auth (Login / Register / Logout)");
    Console.WriteLine("  2. User Management");
    Console.WriteLine("  3. View Schedule");
    Console.WriteLine("  4. Statistics");
    Console.WriteLine("  5. Schedule Management");
    Console.WriteLine("  6. Reference Data");
    Console.WriteLine("  0. Exit");
    Console.Write("Choice: ");

    var choice = Console.ReadLine()?.Trim();
    Console.WriteLine();

    switch (choice)
    {
        case "1":
            await RunSubMenu("Auth", new (string, string, Func<Task>)[]
            {
                ("1", "Login",      async () => savedToken = await DoLogin(userService, currentUserContext)),
                ("2", "Register",   () => DoRegister(userService)),
                ("3", "My Profile", () => { DoMyProfile(currentUserContext); return Task.CompletedTask; }),
                ("4", "Logout",     () => { currentUserContext.Clear(); savedToken = null;
                                            Console.WriteLine("  Logged out."); return Task.CompletedTask; }),
            });
            break;

        case "2":
            if (!currentUserContext.IsAuthenticated || currentUserContext.CurrentUser!.Role != UserRole.Administrator)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("  Доступ лише для адміністраторів.");
                Console.ResetColor();
                break;
            }
            await RunSubMenu("User Management", new (string, string, Func<Task>)[]
            {
                ("1", "Get user by ID",   () => DoGetById(userService)),
                ("2", "Get all users",    () => DoGetAll(userService)),
                ("3", "Change user role", () => DoChangeRole(userService)),
                ("4", "Delete user",      () => DoDelete(userService)),
            });
            break;

        case "3":
            await RunSubMenu("View Schedule", new (string, string, Func<Task>)[]
            {
                ("1", "Schedule by group",    () => DoGetByGroup(scheduleService)),
                ("2", "Schedule by teacher",  () => DoGetByTeacher(scheduleService, currentUserContext)),
                ("3", "Schedule with filters", () => DoGetSchedule(scheduleService)),
                ("4", "Lesson by ID",         () => DoGetLessonById(scheduleService)),
            });
            break;

        case "4":
            await RunSubMenu("Statistics", new (string, string, Func<Task>)[]
            {
                ("1", "Overall statistics", () => DoOverall(statsService)),
                ("2", "By departments",     () => DoByDepartment(statsService)),
                ("3", "By teachers",        () => DoTeacherLoad(statsService)),
                ("4", "By groups",          () => DoGroupLoad(statsService)),
                ("5", "By disciplines",     () => DoDisciplineStats(statsService)),
                ("6", "Busiest day",        () => DoBusiestDay(statsService)),
            });
            break;

        case "5":
            await RunSubMenu("Schedule Management", new (string, string, Func<Task>)[]
            {
                ("1", "Add lesson",    () => DoAddLesson(scheduleService)),
                ("2", "Update lesson", () => DoUpdateLesson(scheduleService)),
                ("3", "Delete lesson", () => DoDeleteLesson(scheduleService)),
            });
            break;

        case "6":
            await RunSubMenu("Reference Data", new (string, string, Func<Task>)[]
            {
                ("1", "All groups",      () => DoGetGroups(scheduleService)),
                ("2", "All teachers",    () => DoGetTeachers(scheduleService)),
                ("3", "All classrooms",  () => DoGetClassrooms(scheduleService)),
                ("4", "All disciplines", () => DoGetDisciplines(scheduleService)),
                ("5", "All departments", () => DoGetDepartments(scheduleService)),
                ("6", "Add group",       () => DoAddGroup(scheduleService)),
                ("7", "Add classroom",   () => DoAddClassroom(scheduleService)),
                ("8", "Add discipline",  () => DoAddDiscipline(scheduleService)),
                ("9", "Add department",  () => DoAddDepartment(scheduleService)),
            });
            break;

        case "0": Console.WriteLine("Bye!"); return;
        default: Console.WriteLine("Unknown option."); break;
    }
}

// ─────────── Pickers ───────────

static int? PickFromList<T>(IList<T> items, Func<T, int> getId, Func<T, string> getLabel,
    string title, bool allowSkip = false)
{
    if (items.Count == 0) { Console.WriteLine("  (список порожній)"); return null; }
    Console.WriteLine($"  ── {title} ──");
    for (int i = 0; i < items.Count; i++)
        Console.WriteLine($"  {i + 1}. {getLabel(items[i])}");
    if (allowSkip) Console.WriteLine("  0. Пропустити");
    Console.Write("  Виберіть номер: ");
    var input = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(input)) return allowSkip ? null : PickFromList(items, getId, getLabel, title, allowSkip);
    if (input == "0" && allowSkip) return null;
    if (int.TryParse(input, out var idx) && idx >= 1 && idx <= items.Count)
        return getId(items[idx - 1]);
    Console.WriteLine("  Невірний вибір.");
    return PickFromList(items, getId, getLabel, title, allowSkip);
}

static async Task<int?> PickGroup(IScheduleService svc, bool allowSkip = false)
{
    var list = (await svc.GetAllGroupsAsync()).ToList();
    return PickFromList(list, g => g.Id, g => $"{g.Name} ({g.DepartmentName})", "Групи", allowSkip);
}

static async Task<int?> PickTeacher(IScheduleService svc, bool allowSkip = false)
{
    var list = (await svc.GetAllTeachersAsync()).ToList();
    return PickFromList(list, t => t.Id, t => $"{t.LastName} {t.FirstName} ({t.DepartmentName})", "Викладачі", allowSkip);
}

static async Task<int?> PickClassroom(IScheduleService svc, bool allowSkip = false)
{
    var list = (await svc.GetAllClassroomsAsync()).ToList();
    return PickFromList(list, c => c.Id, c => $"{c.Number}, {c.Building} ({c.Capacity} місць)", "Аудиторії", allowSkip);
}

static async Task<int?> PickDiscipline(IScheduleService svc, bool allowSkip = false)
{
    var list = (await svc.GetAllDisciplinesAsync()).ToList();
    return PickFromList(list, d => d.Id, d => d.Name, "Дисципліни", allowSkip);
}

static async Task<int?> PickDepartment(IScheduleService svc, bool allowSkip = false)
{
    var list = (await svc.GetAllDepartmentsAsync()).ToList();
    return PickFromList(list, d => d.Id, d => d.Name, "Кафедри", allowSkip);
}

static DayOfWeek? PickDay(bool allowSkip = false)
{
    string[] days = { "Неділя", "Понеділок", "Вівторок", "Середа", "Четвер", "П'ятниця", "Субота" };
    Console.WriteLine("  ── День тижня ──");
    for (int i = 1; i <= 6; i++) Console.WriteLine($"  {i}. {days[i]}");
    Console.WriteLine($"  7. {days[0]}");
    if (allowSkip) Console.WriteLine("  0. Пропустити");
    Console.Write("  Виберіть: ");
    var input = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(input) && allowSkip) return null;
    if (input == "0" && allowSkip) return null;
    if (int.TryParse(input, out var idx) && idx >= 1 && idx <= 7)
        return idx == 7 ? DayOfWeek.Sunday : (DayOfWeek)idx;
    Console.WriteLine("  Невірний вибір.");
    return PickDay(allowSkip);
}

static UserRole? PickRole()
{
    var roles = Enum.GetValues<UserRole>();
    Console.WriteLine("  ── Роль ──");
    for (int i = 0; i < roles.Length; i++)
        Console.WriteLine($"  {i + 1}. {roles[i]}");
    Console.Write("  Виберіть: ");
    var input = Console.ReadLine()?.Trim();
    if (int.TryParse(input, out var idx) && idx >= 1 && idx <= roles.Length)
        return roles[idx - 1];
    Console.WriteLine("  Невірний вибір.");
    return PickRole();
}

static int? PickUser(IList<UserDTO> users)
{
    return PickFromList(users, u => u.Id, u => $"{u.Username} | {u.Email} | {u.Role}", "Користувачі");
}

// ─────────── Handlers ───────────

static void DoMyProfile(ICurrentUserContext ctx)
{
    if (!ctx.IsAuthenticated)
    {
        Console.WriteLine("  Ви не увійшли в систему.");
        return;
    }
    var u = ctx.CurrentUser!;
    Console.WriteLine("  ┌─ Мій профіль ──────────────────────");
    Console.WriteLine($"  │  ID:       {u.Id}");
    Console.WriteLine($"  │  Ім'я:     {u.Username}");
    Console.WriteLine($"  │  Email:    {u.Email}");
    Console.WriteLine($"  │  Роль:     {u.Role}");
    if (u.Role == UserRole.Teacher && u.TeacherFullName != null)
    {
        Console.WriteLine($"  │  Викладач: {u.TeacherFullName}");
        if (u.DepartmentName != null)
            Console.WriteLine($"  │  Кафедра:  {u.DepartmentName}");
    }
    if (u.Role == UserRole.Student && u.GroupName != null)
    {
        Console.WriteLine($"  │  Група:    {u.GroupName}");
    }
    Console.WriteLine("  └────────────────────────────────────");
}

static async Task DoRegister(IUserService svc)
{
    Console.Write("  Username: "); var name = Console.ReadLine()!;
    Console.Write("  Email: "); var email = Console.ReadLine()!;
    Console.Write("  Password: "); var pass = Console.ReadLine()!;
    var role = PickRole();
    if (role == null) return;

    var dto = new RegisterDTO
    {
        Username = name,
        Email = email,
        Password = pass,
        Role = role.Value
    };

    // Teacher — collect teacher info
    if (role == UserRole.Teacher)
    {
        Console.Write("  Прізвище: "); dto.LastName = Console.ReadLine()!;
        Console.Write("  Ім'я: "); dto.FirstName = Console.ReadLine()!;
        Console.Write("  По батькові (Enter — пропустити): "); dto.Patronymic = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(dto.Patronymic)) dto.Patronymic = null;
        var depts = (await svc.GetDepartmentsForRegistrationAsync()).ToList();
        var depId = PickFromList(depts, d => d.Id, d => d.Name, "Кафедри");
        if (depId == null) return;
        dto.DepartmentId = depId.Value;
    }

    // Student — pick group
    if (role == UserRole.Student)
    {
        var groups = (await svc.GetGroupsForRegistrationAsync()).ToList();
        var groupId = PickFromList(groups, g => g.Id, g => $"{g.Name} ({g.DepartmentName})", "Групи");
        if (groupId == null) return;
        dto.GroupId = groupId.Value;
    }

    var result = await svc.RegisterAsync(dto);
    PrintUser(result);
}

static async Task<string?> DoLogin(IUserService svc, ICurrentUserContext ctx)
{
    Console.Write("  Email: "); var email = Console.ReadLine()!;
    Console.Write("  Password: "); var pass = Console.ReadLine()!;

    var token = await svc.LoginAsync(new LoginDTO { Email = email, Password = pass });

    // Fetch full user from DB (with Teacher/Group info)
    var user = await svc.GetByEmailAsync(email);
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
    var users = (await svc.GetAllAsync()).ToList();
    var id = PickUser(users);
    if (id == null) return;
    var role = PickRole();
    if (role == null) return;

    var dto = new ChangeRoleDTO { Role = role.Value };

    // Teacher — collect teacher info
    if (role == UserRole.Teacher)
    {
        Console.Write("  Прізвище: "); dto.LastName = Console.ReadLine()!;
        Console.Write("  Ім'я: "); dto.FirstName = Console.ReadLine()!;
        Console.Write("  По батькові (Enter — пропустити): "); dto.Patronymic = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(dto.Patronymic)) dto.Patronymic = null;
        var depts = (await svc.GetDepartmentsForRegistrationAsync()).ToList();
        var depId = PickFromList(depts, d => d.Id, d => d.Name, "Кафедри");
        if (depId == null) return;
        dto.DepartmentId = depId.Value;
    }

    // Student — pick group
    if (role == UserRole.Student)
    {
        var groups = (await svc.GetGroupsForRegistrationAsync()).ToList();
        var groupId = PickFromList(groups, g => g.Id, g => $"{g.Name} ({g.DepartmentName})", "Групи");
        if (groupId == null) return;
        dto.GroupId = groupId.Value;
    }

    var result = await svc.ChangeRoleAsync(id.Value, dto);
    Console.WriteLine($"  Updated:");
    PrintUser(result);
}

static async Task DoDelete(IUserService svc)
{
    var users = (await svc.GetAllAsync()).ToList();
    var id = PickUser(users);
    if (id == null) return;
    await svc.DeleteAsync(id.Value);
    Console.WriteLine("  Deleted.");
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

static async Task DoDisciplineStats(IStatisticsService svc)
{
    var list = await svc.GetAllDisciplinesAsync();
    foreach (var item in list) PrintNamedStats(item);
}

static async Task DoBusiestDay(IStatisticsService svc)
{
    var (day, count) = await svc.GetBusiestDayAsync();
    Console.WriteLine($"  Busiest day: {day} — {count} lessons");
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
    Console.WriteLine("  Оберіть фільтри (0 — пропустити):");
    var groupId = await PickGroup(svc, allowSkip: true);
    var teacherId = await PickTeacher(svc, allowSkip: true);
    var classroomId = await PickClassroom(svc, allowSkip: true);
    var disciplineId = await PickDiscipline(svc, allowSkip: true);
    var departmentId = await PickDepartment(svc, allowSkip: true);
    var day = PickDay(allowSkip: true);

    Console.Write("  Тиждень (1=непарний, 2=парний, Enter=всі): ");
    var wStr = Console.ReadLine()?.Trim();
    bool? isOddWeek = wStr == "1" ? true : wStr == "2" ? false : null;

    var filter = new FilterDTO
    {
        GroupId = groupId,
        TeacherId = teacherId,
        ClassroomId = classroomId,
        DisciplineId = disciplineId,
        DepartmentId = departmentId,
        DayOfWeek = day,
        IsOddWeek = isOddWeek
    };

    var lessons = (await svc.GetScheduleAsync(filter)).ToList();
    PrintLessonsTable(lessons);
}

static async Task DoGetByGroup(IScheduleService svc)
{
    var id = await PickGroup(svc);
    if (id == null) return;
    PrintLessonsTable((await svc.GetByGroupAsync(id.Value)).ToList());
}

static async Task DoGetByTeacher(IScheduleService svc, ICurrentUserContext ctx)
{
    // Teachers automatically see their own schedule
    if (ctx.CurrentUser?.Role == UserRole.Teacher)
    {
        var tid = ctx.CurrentUser.TeacherId;
        if (tid == null) { Console.WriteLine("  Ваш акаунт не прив'язаний до викладача."); return; }
        Console.WriteLine($"  Розклад для: {ctx.CurrentUser.TeacherFullName}");
        PrintLessonsTable((await svc.GetByTeacherAsync(tid.Value)).ToList());
        return;
    }
    var id = await PickTeacher(svc);
    if (id == null) return;
    PrintLessonsTable((await svc.GetByTeacherAsync(id.Value)).ToList());
}

static async Task DoGetLessonById(IScheduleService svc)
{
    Console.Write("  ID заняття: "); var id = int.Parse(Console.ReadLine()!);
    PrintLesson(await svc.GetByIdAsync(id));
}

// ======== Editing of Schedule ========
static async Task<CreateLessonDTO?> ReadLessonInput(IScheduleService svc)
{
    Console.WriteLine("  ─── Введіть дані заняття ───");

    var day = PickDay();
    if (day == null) return null;

    Console.Write("  Номер пари (1–8): ");
    var num = int.Parse(Console.ReadLine()!);

    Console.Write("  Тиждень (1=непарний, 2=парний): ");
    var wStr = Console.ReadLine()?.Trim();
    var isOddWeek = wStr == "1";

    var discId = await PickDiscipline(svc);
    if (discId == null) return null;
    var teachId = await PickTeacher(svc);
    if (teachId == null) return null;
    var groupId = await PickGroup(svc);
    if (groupId == null) return null;
    var roomId = await PickClassroom(svc);
    if (roomId == null) return null;

    return new CreateLessonDTO
    {
        DayOfWeek = day.Value,
        LessonNumber = num,
        IsOddWeek = isOddWeek,
        DisciplineId = discId.Value,
        TeacherId = teachId.Value,
        GroupId = groupId.Value,
        ClassroomId = roomId.Value
    };
}

static async Task DoAddLesson(IScheduleService svc)
{
    var dto = await ReadLessonInput(svc);
    if (dto == null) return;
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
    var dto = await ReadLessonInput(svc);
    if (dto == null) return;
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
    var depId = await PickDepartment(svc);
    if (depId == null) return;
    var g = await svc.AddGroupAsync(new CreateGroupDTO { Name = name, DepartmentId = depId.Value });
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
        new Dal.User { Id = 9,  Username = "student1",    Email = "student1",    PasswordHash = hash, Role = Dal.UserRole.Student, GroupId = 1 },
        new Dal.User { Id = 10, Username = "student2",    Email = "student2",    PasswordHash = hash, Role = Dal.UserRole.Student, GroupId = 2 }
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