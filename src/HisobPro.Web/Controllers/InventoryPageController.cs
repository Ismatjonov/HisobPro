using Microsoft.AspNetCore.Mvc;

namespace HisobPro.Web.Controllers;

public sealed class InventoryPageController : Controller
{
    [HttpGet("/inventory")]
    public IActionResult Index() => View();
}
