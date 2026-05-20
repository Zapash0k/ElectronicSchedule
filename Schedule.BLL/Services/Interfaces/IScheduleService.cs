<<<<<<< HEAD
﻿using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Schedule.BLL.Services.Interfaces
{
    internal interface Interface1
    {
    }
}
=======
﻿using Schedule.BLL.DTO;
namespace Schedule.BLL.Services.Interfaces;
public interface IScheduleService
{
    Task<IEnumerable<LessonDTO>> GetScheduleAsync(FilterDTO filter);
    Task<IEnumerable<LessonDTO>> GetByGroupAsync(int groupId);
    Task<IEnumerable<LessonDTO>> GetByTeacherAsync(int teacherId);
    Task<LessonDTO> GetByIdAsync(int id);
    Task<LessonDTO> AddLessonAsync(CreateLessonDTO dto);
    Task<LessonDTO> UpdateLessonAsync(int id, CreateLessonDTO dto);
    Task DeleteLessonAsync(int id);
    Task<IEnumerable<object>> GetAllGroupsAsync();
    Task<IEnumerable<object>> GetAllClassroomsAsync();
}
>>>>>>> e44c7f96eeda963b07c5be2db443eef582009813
