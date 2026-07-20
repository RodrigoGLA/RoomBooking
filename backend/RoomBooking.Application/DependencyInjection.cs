using Microsoft.Extensions.DependencyInjection;
using RoomBooking.Application.Appointments;
using RoomBooking.Application.Chat;
using RoomBooking.Application.Rooms;

namespace RoomBooking.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreateAppointmentHandler>();
        services.AddScoped<CancelAppointmentHandler>();
        services.AddScoped<GetMyAppointmentsHandler>();
        services.AddScoped<ListAvailableRoomsHandler>();
        services.AddScoped<GetRoomScheduleHandler>();
        services.AddScoped<SendChatMessageHandler>();
        services.AddScoped<GetChatHistoryHandler>();

        return services;
    }
}
