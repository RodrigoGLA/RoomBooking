using RoomBooking.Application.Abstractions;
using RoomBooking.Domain.Common;
using RoomBooking.Domain.ValueObjects;

namespace RoomBooking.Application.Rooms;

public class GetRoomScheduleHandler
{
    private readonly IRoomRepository _roomRepository;
    private readonly IAppointmentRepository _appointmentRepository;

    public GetRoomScheduleHandler(IRoomRepository roomRepository, IAppointmentRepository appointmentRepository)
    {
        _roomRepository = roomRepository;
        _appointmentRepository = appointmentRepository;
    }

    public async Task<GetRoomScheduleResult> Handle(GetRoomScheduleQuery query, CancellationToken ct)
    {
        var room = await _roomRepository.GetByIdAsync(query.RoomId, ct)
            ?? throw new DomainException($"Room '{query.RoomId}' does not exist.");

        var window = TimeRange.CreateQueryWindow(query.Start, query.End);

        var appointments = await _appointmentRepository.GetActiveByRoomAndRangeAsync(room.Id, window.Start, window.End, ct);
        var blocks = RoomScheduleCalculator.ComputeBlocks(window.Start, window.End, appointments);

        return new GetRoomScheduleResult(room.Id, window.Start, window.End, blocks);
    }
}
