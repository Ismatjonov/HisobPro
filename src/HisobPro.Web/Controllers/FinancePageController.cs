using Microsoft.AspNetCore.Mvc;

namespace HisobPro.Web.Controllers;

public sealed class FinancePageController : Controller
{
    [HttpGet("/finance")]
    public IActionResult Index() => View();
}
