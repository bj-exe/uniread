using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniRead.Data;
using UniRead.Models;
using UniRead.Security;

namespace UniRead.Controllers
{
    [Authorize]
    [StudentOnly]
    public class InboxController : Controller
    {
        public IActionResult Index(int? listingId, int? withUserId)
        {
            int userId = User.UserId();
            IList<Conversation> conversations = MessageRepository.GetConversations(userId);

            InboxViewModel model = new InboxViewModel
            {
                Conversations = conversations,
                SelectedListingId = listingId ?? 0,
                SelectedOtherUserId = withUserId ?? 0,
                Messages = new List<ChatMessage>()
            };

            if (!listingId.HasValue && conversations.Count > 0)
            {
                model.SelectedListingId = conversations[0].ListingId;
                model.SelectedOtherUserId = conversations[0].OtherUserId;
            }

            LoadThread(model, userId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Send(int listingId, int withUserId, string body, string quick)
        {
            string message = string.IsNullOrWhiteSpace(quick)
                ? (body ?? "").Trim()
                : (InboxViewModel.QuickPhrases.Contains(quick) ? quick : "");

            int userId = User.UserId();
            bool valid = message.Length > 0 && message.Length <= 1000 && withUserId != userId
                && ListingRepository.GetById(listingId) != null
                && UserRepository.GetById(withUserId) != null;

            if (valid) MessageRepository.Send(listingId, userId, withUserId, message);

            return RedirectToAction("Index", new { listingId = listingId, withUserId = withUserId });
        }

        private void LoadThread(InboxViewModel model, int userId)
        {
            if (model.SelectedListingId == 0 || model.SelectedOtherUserId == 0) return;

            Listing listing = ListingRepository.GetById(model.SelectedListingId);
            UserAccount other = UserRepository.GetById(model.SelectedOtherUserId);
            if (listing == null || other == null) return;

            MessageRepository.MarkThreadRead(model.SelectedListingId, userId, model.SelectedOtherUserId);

            model.ThreadWith = other.FirstName + " " + other.LastName;
            model.ThreadListingTitle = listing.Title;
            model.Messages = MessageRepository.GetThread(model.SelectedListingId, userId, model.SelectedOtherUserId);
            model.HasThread = true;
        }
    }
}
