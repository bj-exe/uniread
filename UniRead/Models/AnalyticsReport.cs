namespace UniRead.Models;

public class ReportListing
{
    public int Id { get; init; }
    public string Title { get; init; }
    public string Subject { get; init; }
    public string Condition { get; init; }
    public decimal Price { get; init; }
    public int Views { get; init; }
    public DateTime Listed { get; init; }
    public DateTime? Sold { get; init; }
    public string PhotoPath { get; init; }
    public double? Days => (Sold - Listed)?.TotalDays;
    public string Band => Price switch
    {
        < 1000 => "Under 1,000",
        < 2000 => "1,000 – <2,000",
        < 3000 => "2,000 – <3,000",
        < 4000 => "3,000 – <4,000",
        _ => "4,000 and up"
    };
}

public static class AnalyticsReport
{
    public static AnalyticsViewModel Build(AnalyticsFilter filter, List<ReportListing> listings)
    {
        var sold = listings.Where(x => x.Sold.HasValue).ToList();
        var subjects = listings.GroupBy(x => x.Subject).Select(group => new SubjectDemand
        {
            Subject = group.Key,
            SoldCount = group.Count(x => x.Sold.HasValue),
            ActiveCount = group.Count(x => !x.Sold.HasValue),
            TotalViews = group.Sum(x => x.Views),
            AvgDays = group.Average(x => x.Days)
        }).OrderByDescending(x => x.SoldCount).ThenByDescending(x => x.TotalViews)
          .ThenBy(x => x.Subject).ToList();

        var titles = sold.GroupBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var book = group.OrderByDescending(x => x.PhotoPath != null).ThenByDescending(x => x.Listed).First();
                return new TopTextbook
                {
                    Title = book.Title, Subject = book.Subject, PhotoPath = book.PhotoPath,
                    SoldCount = group.Count(), AvgDays = group.Average(x => x.Days.Value),
                    AvgPrice = group.Average(x => x.Price)
                };
            }).OrderByDescending(x => x.SoldCount).ThenBy(x => x.AvgDays).ThenBy(x => x.Title)
              .Take(5).ToList();

        BarChartModel Chart(IEnumerable<IGrouping<string, ReportListing>> groups) =>
            new(groups.Select(g => new BarItem
            {
                Label = g.Key, Value = g.Average(x => x.Days.Value), SoldCount = g.Count()
            }).ToList(), filter.EmptySalesMessage);

        var bySubject = Chart(sold.GroupBy(x => x.Subject)
            .OrderBy(g => g.Average(x => x.Days)).ThenByDescending(g => g.Count()).ThenBy(g => g.Key));
        return new AnalyticsViewModel
        {
            Filter = filter, Listings = listings, Subjects = subjects, Textbooks = titles,
            Summary = new AnalyticsSummary
            {
                ActiveListings = listings.Count - sold.Count, SoldListings = sold.Count,
                AvgDaysToSell = sold.Average(x => x.Days) ?? 0,
                MostDemandedSubject = subjects.FirstOrDefault()?.Subject,
                FastestSubject = bySubject.Items.FirstOrDefault()?.Label
            },
            SubjectChart = bySubject,
            PriceChart = Chart(sold.OrderBy(x => x.Price).GroupBy(x => x.Band)),
            ConditionChart = Chart(sold.GroupBy(x => x.Condition)
                .OrderBy(g => Array.IndexOf(ListingForm.Conditions, g.Key)))
        };
    }
}
