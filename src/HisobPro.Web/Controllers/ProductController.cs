using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace HisobPro.Web.Controllers;

[Authorize]
public class ProductsController : Controller
{
    public IActionResult Index() => View();
}
