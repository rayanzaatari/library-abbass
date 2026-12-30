using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using LibrarySystem.Web.Models;

namespace LibrarySystem.Web.Controllers;

// Public on purpose: visitors need the home page and the error pages before they sign in.
[AllowAnonymous]
public class HomeController(ILogger<HomeController> logger) : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var failure = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        if (failure is not null)
        {
            logger.LogError("Request {RequestId} to {Path} failed with {ErrorType}.",
                RequestId, failure.Path, failure.Error.GetType().Name);
        }

        return View(new ErrorViewModel { RequestId = RequestId });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Status(int id)
    {
        if (id == StatusCodes.Status404NotFound) return View("NotFound");

        var original = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
        logger.LogWarning("Request {RequestId} to {Path} ended with status {StatusCode}.",
            RequestId, original?.OriginalPath, id);

        return View("Error", new ErrorViewModel { RequestId = RequestId });
    }

    private string RequestId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;
}
