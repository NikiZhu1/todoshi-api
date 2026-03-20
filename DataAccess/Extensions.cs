using DataAccess.Repositories;
using DataAccess.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DataAccess;

public static class Extensions
{
    public static IServiceCollection AddDataAccess(this IServiceCollection serviceCollection)
    {
        serviceCollection.AddScoped<IUserRepository, UserRepository>();
        serviceCollection.AddScoped<IToDoRepository, ToDoRepository>();
        serviceCollection.AddScoped<ITimePlanRepository, TimePlanRepository>();
        serviceCollection.AddScoped<ITimeSlotRepository, TimeSlotRepository>();
        serviceCollection.AddScoped<IScheduledTaskRepository, ScheduledTaskRepository>();
        serviceCollection.AddScoped<IUserCalendarRepository, UserCalendarRepository>();
        serviceCollection.AddDbContext<AppContext>(x =>
        {
            x.UseNpgsql("Host=localhost;Database=todoshi;Username=postgres;Password=postgres");
        });
        return serviceCollection;
    }
}
