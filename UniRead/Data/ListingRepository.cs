using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using UniRead.Models;

namespace UniRead.Data
{
    public static class ListingRepository
    {
        public static IList<Listing> Search(BrowseFilter filter)
        {
            DataTable table = Database.Query("dbo.usp_Listing_Search",
                Database.Param("@Subjects", filter.Subject.Count > 0 ? string.Join("|", filter.Subject) : null),
                Database.Param("@Conditions", filter.Condition.Count > 0 ? string.Join("|", filter.Condition) : null),
                Database.Param("@MinPrice", filter.MinPriceValue),
                Database.Param("@MaxPrice", filter.MaxPriceValue),
                Database.Param("@Keyword", string.IsNullOrWhiteSpace(filter.Q) ? null : filter.Q.Trim()),
                Database.Param("@SortBy", filter.SortOrder));
            return MapListings(table);
        }

        public static IList<SubjectCount> GetSubjectCounts()
        {
            List<SubjectCount> counts = new List<SubjectCount>();
            foreach (DataRow row in Database.Query("dbo.usp_Listing_GetSubjectCounts").Rows)
            {
                counts.Add(new SubjectCount { Subject = (string)row["Subject"], Count = (int)row["Cnt"] });
            }
            return counts;
        }

        public static Listing GetById(int listingId)
        {
            DataTable table = Database.Query("dbo.usp_Listing_GetById", Database.Param("@ListingId", listingId));
            return table.Rows.Count == 0 ? null : MapListing(table.Rows[0]);
        }

        public static void IncrementView(int listingId)
        {
            Database.Execute("dbo.usp_Listing_IncrementView", Database.Param("@ListingId", listingId));
        }

        public static IList<Listing> GetBySeller(int sellerId)
        {
            return MapListings(Database.Query("dbo.usp_Listing_GetBySeller", Database.Param("@SellerId", sellerId)));
        }

        public static void Create(Listing listing)
        {
            Database.Execute("dbo.usp_Listing_Create", ListingParameters(listing));
        }

        public static void Update(Listing listing)
        {
            SqlParameter[] common = ListingParameters(listing);
            SqlParameter[] all = new SqlParameter[common.Length + 1];
            common.CopyTo(all, 0);
            all[common.Length] = Database.Param("@ListingId", listing.ListingId);
            Database.Execute("dbo.usp_Listing_Update", all);
        }

        public static void MarkSold(int listingId, int sellerId)
        {
            Database.Execute("dbo.usp_Listing_MarkSold",
                Database.Param("@ListingId", listingId),
                Database.Param("@SellerId", sellerId));
        }

        public static void Delete(int listingId, int sellerId)
        {
            Database.Execute("dbo.usp_Listing_Delete",
                Database.Param("@ListingId", listingId),
                Database.Param("@SellerId", sellerId));
        }

        private static SqlParameter[] ListingParameters(Listing listing)
        {
            return new[]
            {
                Database.Param("@SellerId", listing.SellerId),
                Database.Param("@Title", listing.Title),
                Database.Param("@Author", listing.Author),
                Database.Param("@Subject", listing.Subject),
                Database.Param("@Condition", listing.Condition),
                Database.Param("@Price", listing.Price),
                Database.Param("@ISBN", listing.Isbn),
                Database.Param("@Description", listing.Description),
                Database.Param("@PhotoPath", listing.PhotoPath)
            };
        }

        private static IList<Listing> MapListings(DataTable table)
        {
            List<Listing> listings = new List<Listing>();
            foreach (DataRow row in table.Rows) listings.Add(MapListing(row));
            return listings;
        }

        private static Listing MapListing(DataRow row)
        {
            return new Listing
            {
                ListingId = (int)row["ListingId"],
                SellerId = (int)row["SellerId"],
                SellerName = (string)row["SellerName"],
                Title = (string)row["Title"],
                Author = Database.Text(row, "Author"),
                Subject = (string)row["Subject"],
                Condition = (string)row["Condition"],
                Price = (decimal)row["Price"],
                Isbn = Database.Text(row, "ISBN"),
                Description = Database.Text(row, "Description"),
                PhotoPath = Database.Text(row, "PhotoPath"),
                Status = (string)row["Status"],
                ViewCount = (int)row["ViewCount"],
                CreatedAt = (DateTime)row["CreatedAt"]
            };
        }
    }
}
