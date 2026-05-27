using AutoMapper;
using Schedule.BLL.DTO;
using Schedule.DAL.Entities;
using DalUserRole = Schedule.DAL.Entities.UserRole;

namespace Schedule.BLL.Mapping;

public class ScheduleMappingProfile : Profile
{
    public ScheduleMappingProfile()
    {
        // UserRole enum bridge (DAL ↔ BLL)
        CreateMap<DalUserRole, DTO.UserRole>();
        CreateMap<DTO.UserRole, DalUserRole>();

        // Lesson => LessonDTO
        CreateMap<Lesson, LessonDTO>()
            .ForMember(dto => dto.DisciplineName,
                opt => opt.MapFrom(l => l.Discipline.Name))
            .ForMember(dto => dto.TeacherFullName,
                opt => opt.MapFrom(l =>
                    $"{l.Teacher.LastName} {l.Teacher.FirstName} {l.Teacher.Patronymic}".Trim()))
            .ForMember(dto => dto.GroupName,
                opt => opt.MapFrom(l => l.Group.Name))
            .ForMember(dto => dto.ClassroomNumber,
                opt => opt.MapFrom(l => l.Classroom.Number))
            .ForMember(dto => dto.ClassroomBuilding,
                opt => opt.MapFrom(l => l.Classroom.Building));

        // CreateLessonDTO => Lesson
        CreateMap<CreateLessonDTO, Lesson>();

        // Teacher => TeacherDTO
        CreateMap<Teacher, TeacherDTO>()
            .ForMember(dto => dto.DepartmentName,
                opt => opt.MapFrom(t => t.Department != null ? t.Department.Name : string.Empty));

        // User => UserDTO
        CreateMap<User, UserDTO>()
            .ForMember(dto => dto.GroupName,
                opt => opt.MapFrom(u => u.Group != null ? u.Group.Name : null))
            .ForMember(dto => dto.TeacherId,
                opt => opt.MapFrom(u => u.Teacher != null ? u.Teacher.Id : (int?)null))
            .ForMember(dto => dto.TeacherFullName,
                opt => opt.MapFrom(u => u.Teacher != null
                    ? $"{u.Teacher.LastName} {u.Teacher.FirstName} {u.Teacher.Patronymic}".Trim()
                    : null))
            .ForMember(dto => dto.DepartmentName,
                opt => opt.MapFrom(u => u.Teacher != null && u.Teacher.Department != null
                    ? u.Teacher.Department.Name
                    : null));

        // Group => GroupDTO
        CreateMap<Group, GroupDTO>()
            .ForMember(dto => dto.DepartmentName,
                opt => opt.MapFrom(g => g.Department != null ? g.Department.Name : string.Empty));

        // CreateGroupDTO => Group
        CreateMap<CreateGroupDTO, Group>();

        // Classroom => ClassroomDTO
        CreateMap<Classroom, ClassroomDTO>();
        CreateMap<CreateClassroomDTO, Classroom>();

        // Discipline => DisciplineDTO
        CreateMap<Discipline, DisciplineDTO>();
        CreateMap<CreateDisciplineDTO, Discipline>();

        // Department => DepartmentDTO
        CreateMap<Department, DepartmentDTO>();
        CreateMap<CreateDepartmentDTO, Department>();
    }
}