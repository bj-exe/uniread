using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using UniRead.Models;
using UniRead.Security;

namespace UniRead.Controllers
{
    public class HomeController : Controller
    {
        [StudentOnly]
        public IActionResult Index()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
