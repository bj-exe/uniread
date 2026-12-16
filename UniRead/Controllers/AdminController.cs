using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using UniRead.Data;
using UniRead.Models;
using UniRead.Security;

namespace UniRead.Controllers
{
    [AdminOnly]
    public class AdminController : Controller
    {
        [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult Analytics(string range, DateTime? from, DateTime? to, string subject,
            decimal? minPrice, decimal? maxPrice, string format)
        {
            if (!ModelState.IsValid || subject?.Length > 50 || minPrice < 0 || maxPrice < 0 ||
                minPrice > 99999999.99m || maxPrice > 99999999.99m || minPrice > maxPrice ||
                decimal.Round(minPrice ?? 0, 2) != (minPrice ?? 0) ||
                decimal.Round(maxPrice ?? 0, 2) != (maxPrice ?? 0))
                return BadRequest("Check the date, subject and price range.");

            var filter = ResolveFilter(range, from, to);
            filter.Subject = string.IsNullOrWhiteSpace(subject) ? null : subject;
            filter.MinPrice = minPrice;
            filter.MaxPrice = maxPrice;
            var model = AnalyticsReport.Build(filter, AnalyticsRepository.Listings(filter));
            var name = $"UniRead-analytics-{DateTime.Today:yyyy-MM-dd}";
            if (format == "xlsx")
                return File(AnalyticsExport.Excel(model),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name + ".xlsx");
            if (format == "pdf")
                return File(AnalyticsExport.Pdf(model), "application/pdf", name + ".pdf");

            model.AvailableSubjects = AnalyticsRepository.Subjects();
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return PartialView("_AnalyticsResults", model);
            return View(model);
        }

        private static AnalyticsFilter ResolveFilter(string range, DateTime? from, DateTime? to)
        {
            DateTime today = DateTime.Today;
            string preset = (range ?? "").Trim().ToLowerInvariant();

            int days;
            switch (preset)
            {
                case "7d": days = 7; break;
                case "30d": days = 30; break;
                case "90d": days = 90; break;
                default: days = 0; break;
            }

            if (days > 0)
            {
                return new AnalyticsFilter { Range = preset, From = today.AddDays(-(days - 1)), To = today };
            }

            if (preset == "all" || (!from.HasValue && !to.HasValue))
            {
                return new AnalyticsFilter { Range = "all" };
            }

            DateTime? start = from.HasValue ? from.Value.Date : (DateTime?)null;
            DateTime? end = to.HasValue ? to.Value.Date : (DateTime?)null;
            if (start.HasValue && end.HasValue && start.Value > end.Value)
            {
                DateTime swap = start.Value;
                start = end;
                end = swap;
            }
            return new AnalyticsFilter { Range = "custom", From = start, To = end };
        }

        public IActionResult Accounts()
        {
            return View(new AccountsViewModel { Students = UserRepository.GetAllStudents() });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleActive(int id)
        {
            UserAccount user = UserRepository.GetById(id);
            if (user != null && !user.IsAdmin)
            {
                UserRepository.SetActive(id, !user.IsActive);
                TempData["Success"] = user.IsActive ? "Account suspended." : "Account reactivated.";
            }
            return RedirectToAction("Accounts");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteAccount(int id)
        {
            UserAccount user = UserRepository.GetById(id);
            if (user != null && !user.IsAdmin)
            {
                UserRepository.Delete(id);
                TempData["Success"] = "Account deleted.";
            }
            return RedirectToAction("Accounts");
        }
    }
}
