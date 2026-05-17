using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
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

        return services;
    }
}