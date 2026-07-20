using RoomBooking.Application.Abstractions;

namespace RoomBooking.Application.Chat;

public class GetChatHistoryHandler
{
    private readonly IChatMessageRepository _chatMessageRepository;
    private readonly ICurrentUserService _currentUser;

    public GetChatHistoryHandler(IChatMessageRepository chatMessageRepository, ICurrentUserService currentUser)
    {
        _chatMessageRepository = chatMessageRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<ChatMessageResult>> Handle(GetChatHistoryQuery query, CancellationToken ct)
    {
        var messages = await _chatMessageRepository.GetRecentByUserAsync(_currentUser.UserId, query.Count, ct);

        return messages
            .Select(m => new ChatMessageResult(m.Id, m.Role.ToString(), m.Content, m.CreatedAtUtc))
            .ToList();
    }
}
