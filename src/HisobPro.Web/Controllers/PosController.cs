using Microsoft.AspNetCore.Mvc;

namespace HisobPro.Web.Controllers;

public sealed class PosController : Controller
{
    [HttpGet("/pos")]
    public IActionResult Index() => View();
}
