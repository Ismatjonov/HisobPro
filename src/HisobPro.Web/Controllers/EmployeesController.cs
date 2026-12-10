using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HisobPro.Web.Controllers;

[Authorize]
public sealed class EmployeesController : Controller
{
    public IActionResult Index() => View();
}
