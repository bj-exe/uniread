using Microsoft.AspNetCore.Mvc;
using UniRead.Data;
using UniRead.Models;
using UniRead.Security;

namespace UniRead.Controllers
{
    [StudentOnly]
    public class ListingController : Controller
    {
        public IActionResult Details(int id)
        {
            ListingRepository.IncrementView(id);
            Listing listing = ListingRepository.GetById(id);

            return View(new ListingDetailsViewModel
            {
                Listing = listing,
                IsOwnListing = listing != null && User.Identity.IsAuthenticated && listing.SellerId == User.UserId()
            });
        }
    }
}
