using Microsoft.AspNetCore.Mvc;

namespace PesticideShop.Controllers
{
    public class ErrorController : Controller
    {
        [Route("Error/403")]
        [Route("Error/AccessDenied")]
        public IActionResult AccessDenied()
        {
            return View("~/Views/Shared/AccessDenied.cshtml");
        }
        
        [Route("Error/404")]
        [Route("Error/NotFound")]
        public IActionResult NotFound()
        {
            return View("~/Views/Shared/NotFound.cshtml");
        }
        
        [Route("Error/500")]
        [Route("Error/ServerError")]
        public IActionResult ServerError()
        {
            return View("~/Views/Shared/ServerError.cshtml");
        }
    }
}