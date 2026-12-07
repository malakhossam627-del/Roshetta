using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.DTOs.Safety;
using Roshetta.BLL.Services.Interfaces;
using Roshetta.BLL.Services.Safety;

namespace Roshetta.PL.Controllers
{
    public class AssistantController : SafetyControllerBase
    {
        private readonly IAssistantService _assistant;

        public AssistantController(IAssistantService assistant, ICurrentUserService currentUser) : base(currentUser)
        {
            _assistant = assistant;
        }

        // GET /Assistant            -> latest conversation
        // GET /Assistant/Index/5    -> a specific conversation
        // GET /Assistant?newChat=true -> empty chat
        [HttpGet]
        public async Task<IActionResult> Index(int? id, bool newChat = false)
        {

            var chat = await _assistant.GetChatAsync(CurrentUserId, id, newChat);
            if (chat == null) return NotFound();

            return View(chat);
        }

        // POST: used by the chat box (AJAX returns the new message bubbles) and as a no-JavaScript fallback.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage(SendMessageInput input)
        {

            if (!ModelState.IsValid)
            {
                return Failed(FirstModelError() ?? "Please type a message.", input.ConversationId);
            }

            var result = await _assistant.SendMessageAsync(CurrentUserId, input.ConversationId, input.Message);
            if (!result.Success)
            {
                return Failed(result.Error ?? "Something went wrong. Please try again.", input.ConversationId);
            }

            if (IsAjax)
            {
                Response.Headers["X-Conversation-Id"] = result.ConversationId.ToString();
                var bubbles = new List<MessageDto> { result.UserMessage!, result.AssistantMessage! };
                return PartialView("_ChatMessages", bubbles);
            }

            return RedirectToAction(nameof(Index), new { id = result.ConversationId });
        }

        [HttpGet]
        public async Task<IActionResult> History()
        {

            return View(await _assistant.GetHistoryAsync(CurrentUserId));
        }

        private IActionResult Failed(string error, int? conversationId)
        {
            if (IsAjax) return BadRequest(new { error });

            TempData["ErrorMessage"] = error;
            return RedirectToAction(nameof(Index), new { id = conversationId });
        }
    }
}
