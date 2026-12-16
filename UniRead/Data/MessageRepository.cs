using System;
using System.Collections.Generic;
using System.Data;
using UniRead.Models;

namespace UniRead.Data
{
    public static class MessageRepository
    {
        public static IList<Conversation> GetConversations(int userId)
        {
            List<Conversation> conversations = new List<Conversation>();
            foreach (DataRow row in Database.Query("dbo.usp_Message_GetConversations", Database.Param("@UserId", userId)).Rows)
            {
                conversations.Add(new Conversation
                {
                    ListingId = (int)row["ListingId"],
                    ListingTitle = (string)row["ListingTitle"],
                    OtherUserId = (int)row["OtherUserId"],
                    OtherUserName = (string)row["OtherUserName"],
                    LastMessage = (string)row["LastMessage"],
                    UnreadCount = (int)row["UnreadCount"]
                });
            }
            return conversations;
        }

        public static IList<ChatMessage> GetThread(int listingId, int userId, int otherUserId)
        {
            DataTable table = Database.Query("dbo.usp_Message_GetThread",
                Database.Param("@ListingId", listingId),
                Database.Param("@UserId", userId),
                Database.Param("@OtherUserId", otherUserId));

            List<ChatMessage> messages = new List<ChatMessage>();
            foreach (DataRow row in table.Rows)
            {
                messages.Add(new ChatMessage
                {
                    Body = (string)row["Body"],
                    IsMine = (int)row["SenderId"] == userId
                });
            }
            return messages;
        }

        public static void Send(int listingId, int senderId, int recipientId, string body)
        {
            Database.Execute("dbo.usp_Message_Send",
                Database.Param("@ListingId", listingId),
                Database.Param("@SenderId", senderId),
                Database.Param("@RecipientId", recipientId),
                Database.Param("@Body", body));
        }

        public static void MarkThreadRead(int listingId, int userId, int otherUserId)
        {
            Database.Execute("dbo.usp_Message_MarkThreadRead",
                Database.Param("@ListingId", listingId),
                Database.Param("@UserId", userId),
                Database.Param("@OtherUserId", otherUserId));
        }

        public static int GetUnreadCount(int userId)
        {
            return Database.ScalarInt("dbo.usp_Message_GetUnreadCount", Database.Param("@UserId", userId));
        }
    }
}
