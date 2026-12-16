using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UniRead.Models
{
    public class AccountsViewModel
    {
        public IList<StudentRow> Students { get; set; }
    }

    public class AnalyticsSummary
    {
        public int SoldListings { get; set; }
        public int ActiveListings { get; set; }
        public double AvgDaysToSell { get; set; }
        public string FastestSubject { get; set; }
        public string MostDemandedSubject { get; set; }
    }

    public class BarItem
    {
        public string Label { get; set; }
        public double Value { get; set; }
        public int SoldCount { get; set; }
        public string BarSize { get; set; }
        public string HeightStyle => "height:" + BarSize;

        public string Tooltip
        {
            get
            {
                string days = Value < 1 ? "under a day" : Value.ToString("0.0", CultureInfo.InvariantCulture) + " days";
                return Label + ": " + days + " on average (" + SoldCount + " sold)";
            }
        }
    }

    public class BarChartModel
    {
        public BarChartModel(IList<BarItem> items, string emptyMessage)
        {
            Items = items;
            EmptyMessage = emptyMessage;

            double max = items.Count == 0 ? 0 : items.Max(i => i.Value);
            foreach (BarItem item in items)
            {
                double percent = max > 0 ? Math.Max(4, item.Value / max * 100) : 4;
                item.BarSize = percent.ToString("0.#", CultureInfo.InvariantCulture) + "%";
            }
        }

        public IList<BarItem> Items { get; private set; }
        public string EmptyMessage { get; private set; }
    }

    public class SubjectDemand
    {
        public string Subject { get; set; }
        public int SoldCount { get; set; }
        public int ActiveCount { get; set; }
        public int TotalViews { get; set; }
        public double? AvgDays { get; set; }

        public string AvgDaysText
        {
            get { return SoldCount > 0 && AvgDays.HasValue ? AvgDays.Value.ToString("0.0") : "\u2014"; }
        }
    }

    public class TopTextbook
    {
        public string Title { get; set; }
        public string Subject { get; set; }
        public string PhotoPath { get; set; }
        public int SoldCount { get; set; }
        public double AvgDays { get; set; }
        public decimal AvgPrice { get; set; }
    }

    public class AnalyticsFilter
    {
        public string Subject { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public string Range { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }

        public bool IsFiltered
        {
            get { return From.HasValue || To.HasValue; }
        }

        public string FromText
        {
            get { return From.HasValue ? From.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : ""; }
        }

        public string ToText
        {
            get { return To.HasValue ? To.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : ""; }
        }

        public string Label
        {
            get
            {
                if (!IsFiltered) return "all time";
                if (From.HasValue && To.HasValue)
                {
                    return From.Value.Date == To.Value.Date
                        ? From.Value.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)
                        : From.Value.ToString("MMM d, yyyy", CultureInfo.InvariantCulture) + " \u2013 " + To.Value.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
                }
                return From.HasValue
                    ? "since " + From.Value.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)
                    : "up to " + To.Value.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
            }
        }

        public string EmptySalesMessage
        {
            get { return "No sales match these filters."; }
        }
    }

    public class AnalyticsViewModel
    {
        public List<string> AvailableSubjects { get; set; }
        public List<ReportListing> Listings { get; set; }
        public AnalyticsFilter Filter { get; set; }
        public AnalyticsSummary Summary { get; set; }
        public BarChartModel SubjectChart { get; set; }
        public BarChartModel PriceChart { get; set; }
        public BarChartModel ConditionChart { get; set; }
        public IList<SubjectDemand> Subjects { get; set; }
        public IList<TopTextbook> Textbooks { get; set; }

        public string AvgDaysText
        {
            get { return Summary.SoldListings == 0 ? "\u2014" : Summary.AvgDaysToSell.ToString("0.0"); }
        }

        public string FastestSubjectText
        {
            get { return string.IsNullOrEmpty(Summary.FastestSubject) ? "\u2014" : Summary.FastestSubject; }
        }

        public string TopSubjectText
        {
            get { return string.IsNullOrEmpty(Summary.MostDemandedSubject) ? "\u2014" : Summary.MostDemandedSubject; }
        }
    }
}
