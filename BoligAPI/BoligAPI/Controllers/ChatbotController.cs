using Microsoft.AspNetCore.Mvc;
using BoligLibary.Chatbot;

namespace Chatbot.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatbotController : ControllerBase
    {
        private readonly ChatbotService _chatbot;

        public ChatbotController(ChatbotService chatbot)
        {
            _chatbot = chatbot;
        }

        [HttpPost("ask")]
        public async Task<IActionResult> Ask([FromBody] ChatRequest request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.UserMessage))
                return BadRequest("UserMessage må ikke være tom.");

            try
            {
                var answer = await _chatbot.AskAssistantAsync(request.UserMessage, request.Context);
                return Ok(new ChatResponse(answer));
            }
            catch (HttpRequestException e)
            {
                return Problem(detail: e.Message, statusCode: 502);
            }
        }
    }

    // Records er defineret her og er public så de kan blive serialiseret/bruges af klienter
    public record ChatRequest(string UserMessage, string? Context);
    public record ChatResponse(string AssistantMessage);
}