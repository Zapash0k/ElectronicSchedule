using AutoMapper;
using Schedule.API.ViewModels;
using Schedule.BLL.DTO;

namespace Schedule.API.Mapping;

public class ApiMappingProfile : Profile
{
    public ApiMappingProfile()
    {
        // Запити від клієнта: ViewModel => DTO
        CreateMap<CreateLessonViewModel, CreateLessonDTO>();
        CreateMap<FilterViewModel, FilterDTO>();
        CreateMap<LoginViewModel, LoginDTO>();
        CreateMap<RegisterViewModel, RegisterDTO>();

        // Відповіді клієнту: DTO => ViewModel
        CreateMap<LessonDTO, LessonViewModel>()
            .ForMember(vm => vm.DayOfWeek,
                opt => opt.MapFrom(dto => dto.DayOfWeek.ToString()));

        CreateMap<TeacherDTO, TeacherViewModel>();
        CreateMap<UserDTO, UserViewModel>()
            .ForMember(vm => vm.Role,
                opt => opt.MapFrom(dto => dto.Role.ToString()));
        CreateMap<GroupDTO, GroupViewModel>();
        CreateMap<StatisticsDTO, StatisticsViewModel>();
    }
}