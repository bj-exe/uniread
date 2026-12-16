using System;
using System.Collections.Generic;
using System.Data;
using UniRead.Models;

namespace UniRead.Data
{
    public static class AnalyticsRepository
    {
        public static List<string> Subjects() =>
            Database.Query("dbo.usp_Analytics_Subjects").AsEnumerable()
                .Select(row => (string)row["Subject"]).ToList();

        public static List<ReportListing> Listings(AnalyticsFilter filter)
        {
            var rows = Database.Query("dbo.usp_Analytics_Listings",
                Database.Param("@From", filter.From), Database.Param("@To", filter.To),
                Database.Param("@Subject", filter.Subject), Database.Param("@MinPrice", filter.MinPrice),
                Database.Param("@MaxPrice", filter.MaxPrice));
            return rows.AsEnumerable().Select(row => new ReportListing
            {
                Id = (int)row["ListingId"], Title = (string)row["Title"],
                Subject = (string)row["Subject"], Condition = (string)row["Condition"],
                Price = (decimal)row["Price"], PhotoPath = Database.Text(row,"PhotoPath"),
                Views = (int)row["ViewCount"], Listed = (DateTime)row["CreatedAt"],
                Sold = row.Field<DateTime?>("SoldAt")
            }).ToList();
        }

        public static IList<BarItem> DaysToSellByPriceBand(DateTime? from = null, DateTime? to = null)
        {
            return DaysToSell("dbo.usp_Analytics_DaysToSellByPriceBand", from, to);
        }

        public static IList<PricingInsight> SellerPricingInsights(int sellerId)
        {
            List<PricingInsight> insights = new List<PricingInsight>();
            foreach (DataRow row in Database.Query("dbo.usp_Analytics_SellerPricingInsights", Database.Param("@SellerId", sellerId)).Rows)
            {
                insights.Add(new PricingInsight
                {
                    Title = (string)row["Title"],
                    Subject = (string)row["Subject"],
                    Condition = (string)row["Condition"],
                    Price = (decimal)row["Price"],
                    SimilarSoldCount = (int)row["SimilarSoldCount"],
                    SimilarAvgPrice = Database.Money(row, "SimilarAvgPrice"),
                    SimilarAvgDays = Database.Number(row, "SimilarAvgDays"),
                    SubjectSoldCount = (int)row["SubjectSoldCount"],
                    SubjectAvgPrice = Database.Money(row, "SubjectAvgPrice"),
                    SubjectAvgDays = Database.Number(row, "SubjectAvgDays")
                });
            }
            return insights;
        }

        private static IList<BarItem> DaysToSell(string procedure, DateTime? from, DateTime? to)
        {
            List<BarItem> items = new List<BarItem>();
            foreach (DataRow row in Database.Query(procedure, Database.Param("@From", from), Database.Param("@To", to)).Rows)
            {
                items.Add(new BarItem
                {
                    Label = (string)row["Label"],
                    Value = Database.Number(row, "AvgDays") ?? 0,
                    SoldCount = (int)row["SoldCount"]
                });
            }
            return items;
        }
    }
}
