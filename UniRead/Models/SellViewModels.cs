using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace UniRead.Models
{
    public class ListingForm : IValidatableObject
    {
        public static readonly IEnumerable<SelectListItem> SubjectChoices = new[]
        {
            new SelectListItem { Text = "Select subject", Value = "" },
            new SelectListItem { Text = "Biology", Value = "Biology" },
            new SelectListItem { Text = "Business & Economics", Value = "Economics" },
            new SelectListItem { Text = "Chemistry", Value = "Chemistry" },
            new SelectListItem { Text = "Computer Science", Value = "Computer Science" },
            new SelectListItem { Text = "Mathematics", Value = "Mathematics" },
            new SelectListItem { Text = "Psychology", Value = "Psychology" },
            new SelectListItem { Text = "Other", Value = "Other" }
        };

        public static readonly string[] Conditions = { "New", "Like new", "Good", "Fair" };

        public ListingForm()
        {
            Condition = "Like new";
        }

        public int ListingId { get; set; }

        [Required(ErrorMessage = "Required.")]
        [StringLength(200)]
        public string Title { get; set; }

        [StringLength(150)]
        public string Author { get; set; }

        [Required(ErrorMessage = "Select a subject.")]
        public string Subject { get; set; }

        [StringLength(50)]
        public string OtherSubject { get; set; }

        [Required(ErrorMessage = "Required.")]
        [Range(0, 999999, ErrorMessage = "Enter a valid price.")]
        public decimal? Price { get; set; }

        [StringLength(20)]
        public string Isbn { get; set; }

        public string Condition { get; set; }

        [StringLength(1000)]
        public string Description { get; set; }

        public string ExistingPhotoPath { get; set; }

        public IFormFile Photo { get; set; }

        public bool IsEditing
        {
            get { return ListingId > 0; }
        }

        public string FinalSubject
        {
            get { return Subject == "Other" ? (OtherSubject ?? "").Trim() : Subject; }
        }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Subject == "Other" && string.IsNullOrWhiteSpace(OtherSubject))
            {
                yield return new ValidationResult("Type the subject for this book.", new[] { "OtherSubject" });
            }

            if (Array.IndexOf(Conditions, Condition) < 0)
            {
                yield return new ValidationResult("Choose a condition.", new[] { "Condition" });
            }
        }
    }

    public class SellDashboardViewModel
    {
        public IList<Listing> Listings { get; set; }
        public int ActiveCount { get; set; }
        public int TotalViews { get; set; }
        public int UnreadCount { get; set; }
        public BarChartModel PriceBands { get; set; }
        public IList<PricingInsight> Insights { get; set; }
    }

    public class PricingInsight
    {
        public string Title { get; set; }
        public string Subject { get; set; }
        public string Condition { get; set; }
        public decimal Price { get; set; }
        public int SimilarSoldCount { get; set; }
        public decimal? SimilarAvgPrice { get; set; }
        public double? SimilarAvgDays { get; set; }
        public int SubjectSoldCount { get; set; }
        public decimal? SubjectAvgPrice { get; set; }
        public double? SubjectAvgDays { get; set; }

        public bool HasTrend
        {
            get { return SimilarSoldCount > 0 || SubjectSoldCount > 0; }
        }

        private bool UseSimilar
        {
            get { return SimilarSoldCount > 0; }
        }

        private decimal AveragePrice
        {
            get { return (UseSimilar ? SimilarAvgPrice : SubjectAvgPrice) ?? 0m; }
        }

        public string Verdict
        {
            get
            {
                if (AveragePrice <= 0) return "In line with sold books";
                decimal difference = (Price - AveragePrice) / AveragePrice;
                if (difference > 0.10m) return "Priced above average";
                if (difference < -0.10m) return "Priced below average";
                return "In line with sold books";
            }
        }

        public string VerdictClass
        {
            get
            {
                switch (Verdict)
                {
                    case "Priced above average": return "above";
                    case "Priced below average": return "below";
                    default: return "even";
                }
            }
        }

        public string Summary
        {
            get
            {
                double days = (UseSimilar ? SimilarAvgDays : SubjectAvgDays) ?? 0;
                int sold = UseSimilar ? SimilarSoldCount : SubjectSoldCount;
                string what = UseSimilar ? "Similar sold books" : "Sold " + Subject + " books";
                string time = days < 1 ? "under a day" : "about " + days.ToString("0.#") + " days";
                return what + " averaged \u20b1" + AveragePrice.ToString("N0") + " and sold in " + time + " (" + sold + " sold).";
            }
        }
    }
}
