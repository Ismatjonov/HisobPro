using Microsoft.AspNetCore.Mvc;

namespace HisobPro.Web.Controllers;

public sealed class BankCashPageController : Controller
{
    [HttpGet("/bank-cash")]
    public IActionResult Index() => View("~/Views/BankCash/Index.cshtml");
}
