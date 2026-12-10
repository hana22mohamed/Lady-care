using ladycare.Services;
using Microsoft.AspNetCore.Mvc;

namespace ladycare.Controllers
{
    public class ChatController : Controller
    {
        private readonly ChatService _chat;

        public ChatController(ChatService chat)
        {
            _chat = chat;
        }

        // POST /Chat/Node  (body: id=hours)
        [HttpPost]
        public async Task<IActionResult> Node(string? id)
        {
            return Json(await _chat.GetNodeAsync(id));
        }
    }
}
