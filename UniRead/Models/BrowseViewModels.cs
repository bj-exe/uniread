using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;

namespace UniRead.Models
{
    public class BrowseFilter
    {
        public BrowseFilter()
        {
            Subject = new List<string>();
            Condition = new List<string>();
        }

        public string Q { get; set; }
        public List<string> Subject { get; set; }
        public List<string> Condition { get; set; }
        public string MinPrice { get; set; }
        public string MaxPrice { get; set; }
        public string Sort { get; set; }
        public int Page { get; set; } = 1;

        public decimal? MinPriceValue
        {
            get { return ParsePrice(MinPrice); }
        }

        public decimal? MaxPriceValue
        {
            get { return ParsePrice(MaxPrice); }
        }

        public string SortOrder
        {
            get { return Sort == "price_asc" || Sort == "price_desc" ? Sort : "newest"; }
        }

        public string ToggleSubject(string value)
        {
            BrowseFilter copy = Copy();
            if (!copy.Subject.Remove(value)) copy.Subject.Add(value);
            return copy.ToQueryString();
        }

        public string ToggleCondition(string value)
        {
            BrowseFilter copy = Copy();
            if (!copy.Condition.Remove(value)) copy.Condition.Add(value);
            return copy.ToQueryString();
        }

        public string ToQueryString(int page = 1)
        {
            List<string> pairs = new List<string>();
            Add(pairs, "q", Q);
            foreach (string subject in Subject) Add(pairs, "subject", subject);
            foreach (string condition in Condition) Add(pairs, "condition", condition);
            Add(pairs, "minPrice", MinPrice);
            Add(pairs, "maxPrice", MaxPrice);
            if (SortOrder != "newest") Add(pairs, "sort", SortOrder);
            if (page > 1) Add(pairs, "page", page.ToString(CultureInfo.InvariantCulture));
            return pairs.Count == 0 ? "" : "?" + string.Join("&", pairs);
        }

        private BrowseFilter Copy()
        {
            return new BrowseFilter
            {
                Q = Q,
                Subject = new List<string>(Subject),
                Condition = new List<string>(Condition),
                MinPrice = MinPrice,
                MaxPrice = MaxPrice,
                Sort = Sort
            };
        }

        private static void Add(List<string> pairs, string key, string value)
        {
            if (!string.IsNullOrWhiteSpace(value)) pairs.Add(key + "=" + WebUtility.UrlEncode(value.Trim()));
        }

        private static decimal? ParsePrice(string text)
        {
            text = (text ?? "").Trim().TrimStart('$', '\u20b1');
            decimal value;
            return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out value) ? value : (decimal?)null;
        }
    }

    public class FilterChip
    {
        public string Label { get; set; }
        public int? Count { get; set; }
        public bool Selected { get; set; }
        public string QueryString { get; set; }
    }

    public class BrowseViewModel
    {
        public const int PageSize = 12;
        public int PageCount => Math.Max(1, (Results.Count + PageSize - 1) / PageSize);
        public int CurrentPage => Math.Clamp(Filter.Page, 1, PageCount);
        public IEnumerable<Listing> VisibleResults => Results.Skip((CurrentPage - 1) * PageSize).Take(PageSize);

        public BrowseFilter Filter { get; set; }
        public IList<Listing> Results { get; set; }
        public IList<FilterChip> SubjectChips { get; set; }
        public IList<FilterChip> ConditionChips { get; set; }
    }

    public class ListingDetailsViewModel
    {
        public Listing Listing { get; set; }
        public bool IsOwnListing { get; set; }
    }
}
