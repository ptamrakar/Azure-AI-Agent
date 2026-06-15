using ChatBackend.Models;
using ChatBackend.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChatBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChatController : ControllerBase
{
    private readonly AzureAgentService _agentService;
    private readonly ILogger<ChatController> _logger;

    public ChatController(AzureAgentService agentService, ILogger<ChatController> logger)
    {
        _agentService = agentService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<ActionResult<ChatResponse>> Post([FromBody] ChatRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new ChatResponse { Success = false, Error = "Message cannot be empty." });

        try
        {
            var (reply, conversationId) = await _agentService.SendMessageAsync(
                request.Message, request.ConversationId);

            return Ok(new ChatResponse
            {
                Reply = reply,
                ConversationId = conversationId,
                Success = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Chat controller error");
            return StatusCode(500, new ChatResponse
            {
                Success = false,
                Error = "An error occurred. Check the backend logs for details."
            });
        }
    }
}
