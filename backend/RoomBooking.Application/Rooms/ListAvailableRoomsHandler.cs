using RoomBooking.Application.Abstractions;
using RoomBooking.Domain.ValueObjects;

namespace RoomBooking.Application.Rooms;

public class ListAvailableRoomsHandler
{
    private readonly IRoomRepository _roomRepository;
    private readonly IAppointmentRepository _appointmentRepository;

    public ListAvailableRoomsHandler(IRoomRepository roomRepository, IAppointmentRepository appointmentRepository)
    {
        _roomRepository = roomRepository;
        _appointmentRepository = appointmentRepository;
    }

    public async Task<IReadOnlyList<AvailableRoomResult>> Handle(ListAvailableRoomsQuery query, CancellationToken ct)
    {
        var window = TimeRange.CreateQueryWindow(query.Start, query.End);

        var rooms = await _roomRepository.GetAllAsync(ct);
        var results = new List<AvailableRoomResult>();

        foreach (var room in rooms)
        {
            var appointments = await _appointmentRepository.GetActiveByRoomAndRangeAsync(room.Id, window.Start, window.End, ct);
            var blocks = RoomScheduleCalculator.ComputeBlocks(window.Start, window.End, appointments);

            if (blocks.Any(b => b.Status == ScheduleBlockStatus.Available))
                results.Add(new AvailableRoomResult(room.Id, room.Capacity));
        }

        return results;
    }
}
