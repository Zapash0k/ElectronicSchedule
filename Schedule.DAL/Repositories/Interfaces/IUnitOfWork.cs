<<<<<<< HEAD
﻿namespace Schedule.DAL.Repositories.Interfaces;
=======
﻿using Schedule.DAL.Entities;
namespace Schedule.DAL.Repositories.Interfaces;
>>>>>>> e44c7f96eeda963b07c5be2db443eef582009813

public interface IUnitOfWork : IDisposable
{
    ILessonRepository Lessons { get; }
    ITeacherRepository Teachers { get; }
    IRepository<Group> Groups { get; }
    IRepository<Classroom> Classrooms { get; }
    IRepository<Discipline> Disciplines { get; }
    IRepository<Department> Departments { get; }
    IRepository<User> Users { get; }

    Task<int> SaveAsync();
}
