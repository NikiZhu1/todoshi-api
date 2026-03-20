using BusinessLogic.Services;
using BusinessLogic.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessLogic;

public static class Extensions
{
    public static IServiceCollection AddBusinessLogic(this IServiceCollection serviceCollection)
    {
        serviceCollection.AddScoped<IUserService, UserService>();
        serviceCollection.AddScoped<IToDoService, ToDoService>();
        serviceCollection.AddScoped<ITimePlanService, TimePlanService>();
        serviceCollection.AddScoped<ITimeSlotService, TimeSlotService>();
        serviceCollection.AddScoped<IScheduledTaskService, ScheduledTaskService>();
        serviceCollection.AddScoped<IToDoPlanningService, ToDoPlanningService>();
        serviceCollection.AddScoped<IUserCalendarService, UserCalendarService>();
        return serviceCollection;
    }
}
