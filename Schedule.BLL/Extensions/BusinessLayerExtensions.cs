using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Schedule.BLL.Mapping;
using Schedule.DAL.Context;
using Schedule.DAL.Repositories;
using Schedule.DAL.Repositories.Interfaces;

namespace Schedule.BLL.Extensions;

public static class BusinessLayerExtensions
{
    public static IServiceCollection AddBusinessLayer(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<ScheduleContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddAutoMapper(cfg => cfg.AddProfile<ScheduleMappingProfile>());

        // BLL сервіси — Програміст 2 і 3 додадуть свої після реалізації

        return services;
    }
}