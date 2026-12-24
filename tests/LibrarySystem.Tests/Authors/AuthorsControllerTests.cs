using System.Globalization;
using LibrarySystem.Application.Authors;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Infrastructure.Persistence.Repositories;
using LibrarySystem.Web;
using LibrarySystem.Web.Controllers;
using LibrarySystem.Web.Models.Authors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace LibrarySystem.Tests.Authors;

// If the form's own check is skipped, the domain rule must still reach
// the page as a message in the user's language.
public class AuthorsControllerTests
{
    [Theory]
    [InlineData("en", "Enter the author's name.")]
    [InlineData("fr", "Saisissez le nom de l'auteur.")]
    [InlineData("ar", "أدخل اسم المؤلف.")]
    public async Task Empty_name_shows_a_message_on_the_form(string culture, string message)
    {
        CultureInfo.CurrentUICulture = new CultureInfo(culture);

        using var database = new TestDatabase();
        await using var context = database.CreateContext();
        var author = new Author("Rowling");
        context.Add(author);
        await context.SaveChangesAsync();

        await using var services = CreateServices();
        AuthorsController NewController() => new(
            new AuthorService(new AuthorRepository(context)),
            services.GetRequiredService<IStringLocalizer<SharedResource>>())
        {
            ControllerContext = new() { HttpContext = new DefaultHttpContext { RequestServices = services } },
        };

        var empty = new AuthorFormViewModel { Name = " " };
        var create = NewController();
        AssertShowsMessage(await create.Create(empty), create);
        var edit = NewController();
        AssertShowsMessage(await edit.Edit(author.Id, empty), edit);

        void AssertShowsMessage(IActionResult result, Controller controller)
        {
            Assert.IsType<ViewResult>(result);
            var error = Assert.Single(controller.ModelState["Name"]!.Errors);
            Assert.Equal(message, error.ErrorMessage);
        }
    }

    private static ServiceProvider CreateServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization(options => options.ResourcesPath = "Resources");
        services.AddControllersWithViews();
        return services.BuildServiceProvider();
    }
}
