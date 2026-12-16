using System.Collections.Generic;

namespace UniRead.Models
{
    public class Conversation
    {
        public int ListingId { get; set; }
        public string ListingTitle { get; set; }
        public int OtherUserId { get; set; }
        public string OtherUserName { get; set; }
        public string LastMessage { get; set; }
        public int UnreadCount { get; set; }
    }

    public class ChatMessage
    {
        public string Body { get; set; }
        public bool IsMine { get; set; }
    }

    public class InboxViewModel
    {
        public static readonly string[] QuickPhrases =
        {
            "Is it still available?",
            "Is the price negotiable?",
            "Can you send more photos?",
            "What condition is it in?",
            "Where can we meet on campus?",
            "What time works for you?",
            "I'll take it!",
            "Thank you!"
        };

        public IList<Conversation> Conversations { get; set; }
        public int SelectedListingId { get; set; }
        public int SelectedOtherUserId { get; set; }
        public bool HasThread { get; set; }
        public string ThreadWith { get; set; }
        public string ThreadListingTitle { get; set; }
        public IList<ChatMessage> Messages { get; set; }
    }
}
