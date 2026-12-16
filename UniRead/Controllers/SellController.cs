using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniRead.Data;
using UniRead.Models;
using UniRead.Security;

namespace UniRead.Controllers
{
    [Authorize]
    [StudentOnly]
    public class SellController : Controller
    {
        private readonly IWebHostEnvironment _env;

        public SellController(IWebHostEnvironment env)
        {
            _env = env;
        }

        public IActionResult Index()
        {
            int userId = User.UserId();
            IList<Listing> listings = ListingRepository.GetBySeller(userId);

            return View(new SellDashboardViewModel
            {
                Listings = listings,
                ActiveCount = listings.Count(l => !l.IsSold),
                TotalViews = listings.Sum(l => l.ViewCount),
                UnreadCount = MessageRepository.GetUnreadCount(userId),
                PriceBands = new BarChartModel(AnalyticsRepository.DaysToSellByPriceBand(),
                    "No sales recorded yet. Once books start selling, you'll see which price ranges sell fastest."),
                Insights = AnalyticsRepository.SellerPricingInsights(userId)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult MarkSold(int id)
        {
            ListingRepository.MarkSold(id, User.UserId());
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            ListingRepository.Delete(id, User.UserId());
            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View("Edit", new ListingForm());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(ListingForm form)
        {
            return Save(form);
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            Listing listing = ListingRepository.GetById(id);
            if (listing == null || listing.SellerId != User.UserId() || listing.IsSold)
            {
                return RedirectToAction("Index");
            }

            bool knownSubject = ListingForm.SubjectChoices.Any(s => s.Value == listing.Subject);
            return View(new ListingForm
            {
                ListingId = listing.ListingId,
                Title = listing.Title,
                Author = listing.Author,
                Subject = knownSubject ? listing.Subject : "Other",
                OtherSubject = knownSubject ? null : listing.Subject,
                Price = listing.Price,
                Isbn = listing.Isbn,
                Condition = listing.Condition,
                Description = listing.Description,
                ExistingPhotoPath = listing.PhotoPath
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(ListingForm form)
        {
            return Save(form);
        }

        private IActionResult Save(ListingForm form)
        {
            CheckPhoto(form.Photo);

            if (!ModelState.IsValid)
            {
                if (form.IsEditing)
                {
                    Listing existing = ListingRepository.GetById(form.ListingId);
                    if (existing != null && existing.SellerId == User.UserId()) form.ExistingPhotoPath = existing.PhotoPath;
                }
                return View("Edit", form);
            }

            Listing listing = new Listing
            {
                ListingId = form.ListingId,
                SellerId = User.UserId(),
                Title = form.Title.Trim(),
                Author = BlankToNull(form.Author),
                Subject = form.FinalSubject,
                Condition = form.Condition,
                Price = form.Price.Value,
                Isbn = BlankToNull(form.Isbn),
                Description = BlankToNull(form.Description),
                PhotoPath = SavePhoto(form.Photo)
            };

            if (form.IsEditing) ListingRepository.Update(listing);
            else ListingRepository.Create(listing);

            return RedirectToAction("Index");
        }

        private void CheckPhoto(IFormFile photo)
        {
            if (photo == null || photo.Length == 0) return;

            string extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
            {
                ModelState.AddModelError("Photo", "Photos must be a JPG or PNG file.");
            }
            else if (photo.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError("Photo", "Photos must be 5MB or smaller.");
            }
        }

        private string SavePhoto(IFormFile photo)
        {
            if (photo == null || photo.Length == 0) return null;

            string fileName = Guid.NewGuid().ToString("N") + Path.GetExtension(photo.FileName).ToLowerInvariant();
            string folder = Path.Combine(_env.WebRootPath, "Uploads");
            Directory.CreateDirectory(folder);
            using (FileStream stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
            {
                photo.CopyTo(stream);
            }
            return "~/Uploads/" + fileName;
        }

        private static string BlankToNull(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
