using Microsoft.AspNetCore.Mvc;

namespace HisobPro.Web.Controllers;

public sealed class EconometricPageController : Controller
{
    [HttpGet("/economic-analysis")]
    public IActionResult Index() => View("~/Views/Econometric/Index.cshtml");
}
