using Microsoft.Extensions.DependencyInjection;
using RoomBooking.Application.Appointments;

namespace RoomBooking.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreateAppointmentHandler>();

        return services;
    }
}
