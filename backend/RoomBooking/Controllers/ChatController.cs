using Microsoft.AspNetCore.Mvc;
using RoomBooking.Application.Chat;
using RoomBooking.Contracts.Chat;

namespace RoomBooking.Controllers;

[ApiController]
[Route("api/chat")]
public class ChatController : ControllerBase
{
    private readonly SendChatMessageHandler _sendChatMessageHandler;
    private readonly GetChatHistoryHandler _getChatHistoryHandler;

    public ChatController(
        SendChatMessageHandler sendChatMessageHandler,
        GetChatHistoryHandler getChatHistoryHandler)
    {
        _sendChatMessageHandler = sendChatMessageHandler;
        _getChatHistoryHandler = getChatHistoryHandler;
    }

    [HttpPost]
    public async Task<IActionResult> Send(SendChatMessageRequest request, CancellationToken ct)
    {
        var result = await _sendChatMessageHandler.Handle(new SendChatMessageCommand(request.Message), ct);

        return Ok(new SendChatMessageResponse(result.Reply));
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory([FromQuery] int count, CancellationToken ct)
    {
        var query = count > 0 ? new GetChatHistoryQuery(count) : new GetChatHistoryQuery();
        var result = await _getChatHistoryHandler.Handle(query, ct);

        var response = result
            .Select(m => new ChatMessageResponse(m.Id, m.Role, m.Content, m.CreatedAtUtc))
            .ToList();

        return Ok(response);
    }
}
