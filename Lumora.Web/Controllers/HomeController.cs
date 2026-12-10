using System.Diagnostics;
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

        [HttpGet]
        public IActionResult Privacy() => View();

        [HttpGet]
        public IActionResult Terms() => View();

        [HttpGet]
        public IActionResult HonorCode() => View();

        [HttpGet]
        public IActionResult Security() => View();

        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            ViewBag.RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
            return View();
        }
    }
}
