using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace LibrarySystem.Web.Controllers;

// Public on purpose: the language can be changed before signing in.
[AllowAnonymous]
public class LanguageController(IOptions<RequestLocalizationOptions> localizationOptions) : Controller
{
    // Saves the chosen language in a cookie, then goes back to the page the user was on.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SetLanguage(string culture, string? returnUrl)
    {
        var isSupported = localizationOptions.Value.SupportedUICultures?
            .Any(c => c.Name == culture) == true;

        if (isSupported)
        {
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    IsEssential = true,
                    HttpOnly = true,
                    SameSite = SameSiteMode.Lax
                });
        }

        // Only redirect inside this site, never to an address from outside.
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }
}
