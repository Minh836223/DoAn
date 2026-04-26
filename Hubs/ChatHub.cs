using Microsoft.AspNetCore.SignalR;
using SmartTutor.Services;
using System.Threading.Tasks;

namespace SmartTutor.Hubs
{
    public class ChatHub : Hub
    {
        private readonly GeminiService _geminiService;

        public ChatHub(GeminiService geminiService)
        {
            _geminiService = geminiService;
        }

        public async Task SendMessageToAI(string userMessage, string courseContext)
        {
            // First, echo the user's message back to their screen immediately
            await Clients.Caller.SendAsync("ReceiveMessage", "Bạn", userMessage);

            // Call the Gemini API with the message and the optional context
            var aiResponse = await _geminiService.GenerateResponseAsync(userMessage, courseContext);

            // Send the AI's response back to the client
            await Clients.Caller.SendAsync("ReceiveMessage", "SmartTutor AI", aiResponse);
        }
    }
}
