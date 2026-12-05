using Lumora.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lumora.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {
        private readonly ICourseCatalogService _catalogService;

        public HomeController(ICourseCatalogService catalogService)
        {
            _catalogService = catalogService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await _catalogService.GetLandingPageAsync();
            return View(model);
        }
    }
}
