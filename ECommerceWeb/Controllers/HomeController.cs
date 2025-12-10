using Microsoft.AspNetCore.Mvc;

namespace ECommerceWeb.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index() => View();
        public IActionResult Privacy() => View();
    }
}