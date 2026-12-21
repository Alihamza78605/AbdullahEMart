using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AbdullahEMart.Data;

namespace AbdullahEMart.Areas.Admin.Controllers;

/// <summary>Base class for the admin area: Admin role only, enforced server-side.</summary>
[Area("Admin")]
[Authorize(Roles = DbInitializer.AdminRole)]
public abstract class AdminBaseController : Controller
{
}
