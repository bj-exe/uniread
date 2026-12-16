using System.Linq;
using Microsoft.AspNetCore.Mvc;
using UniRead.Data;
using UniRead.Models;
using UniRead.Security;

namespace UniRead.Controllers
{
    [StudentOnly]
    public class BrowseController : Controller
    {
        public IActionResult Index(BrowseFilter filter)
        {
            BrowseViewModel model = new BrowseViewModel
            {
                Filter = filter,
                Results = ListingRepository.Search(filter),
                SubjectChips = ListingRepository.GetSubjectCounts()
                    .Select(s => new FilterChip
                    {
                        Label = s.Subject,
                        Count = s.Count,
                        Selected = filter.Subject.Contains(s.Subject),
                        QueryString = filter.ToggleSubject(s.Subject)
                    }).ToList(),
                ConditionChips = ListingForm.Conditions
                    .Select(c => new FilterChip
                    {
                        Label = c,
                        Selected = filter.Condition.Contains(c),
                        QueryString = filter.ToggleCondition(c)
                    }).ToList()
            };
            return View(model);
        }
    }
}
