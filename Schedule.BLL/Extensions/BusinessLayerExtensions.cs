<<<<<<< HEAD
﻿using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Schedule.BLL.Mapping;
=======
﻿using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Schedule.BLL.Mapping;
using Schedule.BLL.Services;
using Schedule.BLL.Services.Interfaces;
>>>>>>> e44c7f96eeda963b07c5be2db443eef582009813
using Schedule.DAL.Context;
using Schedule.DAL.Repositories;
using Schedule.DAL.Repositories.Interfaces;

namespace Schedule.BLL.Extensions;

<<<<<<< HEAD
public static class BusinessLayerExtensions
=======
public static class BllExtensions 
>>>>>>> e44c7f96eeda963b07c5be2db443eef582009813
{
    public static IServiceCollection AddBusinessLayer(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<ScheduleContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
<<<<<<< HEAD

        services.AddAutoMapper(cfg => cfg.AddProfile<ScheduleMappingProfile>());

        // BLL сервіси — Програміст 2 і 3 додадуть свої після реалізації
=======
        services.AddAutoMapper(cfg => cfg.AddProfile<ScheduleMappingProfile>());
        services.AddScoped<IScheduleService, ScheduleService>();
>>>>>>> e44c7f96eeda963b07c5be2db443eef582009813

        return services;
    }
}