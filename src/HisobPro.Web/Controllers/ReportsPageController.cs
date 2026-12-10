using Microsoft.AspNetCore.Mvc;

namespace HisobPro.Web.Controllers;

public sealed class ReportsPageController : Controller
{
    [HttpGet("/reports")]
    public IActionResult Index() => View("~/Views/Reports/Index.cshtml");
}
