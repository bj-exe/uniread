using System;

namespace UniRead.Models
{
    public class Listing
    {
        public int ListingId { get; set; }
        public int SellerId { get; set; }
        public string SellerName { get; set; }
        public string Title { get; set; }
        public string Author { get; set; }
        public string Subject { get; set; }
        public string Condition { get; set; }
        public decimal Price { get; set; }
        public string Isbn { get; set; }
        public string Description { get; set; }
        public string PhotoPath { get; set; }
        public string Status { get; set; }
        public int ViewCount { get; set; }
        public DateTime CreatedAt { get; set; }

        public bool IsSold
        {
            get { return string.Equals(Status, "Sold", StringComparison.OrdinalIgnoreCase); }
        }

        public string SellerInitials
        {
            get
            {
                if (string.IsNullOrWhiteSpace(SellerName)) return "?";
                string[] parts = SellerName.Split(' ');
                return parts.Length > 1 ? parts[0].Substring(0, 1) + parts[parts.Length - 1].Substring(0, 1) : parts[0].Substring(0, 1);
            }
        }

        public string ListedAgo
        {
            get
            {
                TimeSpan span = DateTime.Now - CreatedAt;
                if (span.TotalMinutes < 60) return (int)span.TotalMinutes + " minutes ago";
                if (span.TotalHours < 24) return (int)span.TotalHours + " hours ago";
                return (int)span.TotalDays + " days ago";
            }
        }
    }

    public class SubjectCount
    {
        public string Subject { get; set; }
        public int Count { get; set; }
    }

    public static class BookCover
    {
        public static string Style(string photoPath, string subject)
        {
            if (string.IsNullOrEmpty(photoPath))
            {
                return "background-color:" + PlaceholderColor(subject) + ";";
            }

            string path = photoPath.StartsWith("~/") ? photoPath.Substring(1) : photoPath;
            string url = path.Replace(" ", "%20").Replace("(", "%28").Replace(")", "%29");
            return "background-image:url(" + url + ");";
        }

        private static string PlaceholderColor(string subject)
        {
            switch ((subject ?? "").ToLowerInvariant())
            {
                case "economics": return "#1c2a63";
                case "chemistry": return "#d99a2b";
                case "biology": return "#1f6f54";
                case "psychology": return "#c2543f";
                default: return "#26357a";
            }
        }
    }
}
