using System.Reflection;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Web.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibrarySystem.Tests.Security;

// Reads the attributes on every controller action, so a new page
// can't be added without deciding who may open it.
public class AuthorizationRulesTests
{
    private static readonly List<MethodInfo> Actions = typeof(HomeController).Assembly.GetTypes()
        .Where(type => type.IsSubclassOf(typeof(Controller)) && !type.IsAbstract)
        .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        .Where(method => !method.IsSpecialName && !method.IsDefined(typeof(NonActionAttribute)))
        .ToList();

    [Fact]
    public void Every_action_says_who_may_use_it()
    {
        var undecided = Actions.Where(a => !Has<AuthorizeAttribute>(a) && !Has<AllowAnonymousAttribute>(a));

        Assert.NotEmpty(Actions);
        Assert.Empty(undecided.Select(Name));
    }

    [Fact]
    public void Only_these_actions_are_public()
    {
        string[] expected =
        [
            "Account.AccessDenied", "Account.Login", "Account.Register",
            "Home.Error", "Home.Index", "Home.Privacy", "Home.Status",
            "Language.SetLanguage",
        ];

        var actual = Actions.Where(Has<AllowAnonymousAttribute>).Select(Name).Distinct().Order(StringComparer.Ordinal);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Every_post_checks_the_antiforgery_token()
    {
        var posts = Actions.Where(a => a.IsDefined(typeof(HttpPostAttribute))).ToList();

        Assert.NotEmpty(posts);
        Assert.Empty(posts.Where(a => !Has<ValidateAntiForgeryTokenAttribute>(a)).Select(Name));
    }

    // If a controller is opened to the wrong role by mistake, this test fails.
    [Theory]
    [InlineData(typeof(UsersController), AppRoles.Admin)]
    [InlineData(typeof(DashboardController), AppRoles.Staff)]
    [InlineData(typeof(LoansController), AppRoles.Staff)]
    [InlineData(typeof(StockController), AppRoles.Staff)]
    [InlineData(typeof(AuthorsController), AppRoles.Staff)]
    [InlineData(typeof(CategoriesController), AppRoles.Staff)]
    [InlineData(typeof(MyLoansController), AppRoles.Borrower)]
    public void Each_controller_is_open_only_to_its_roles(Type controller, string expectedRoles) =>
        Assert.Equal(expectedRoles, controller.GetCustomAttribute<AuthorizeAttribute>()!.Roles);

    // Everyone who is signed in can read the catalogue, but only staff can change it.
    [Theory]
    [InlineData(nameof(BooksController.Create))]
    [InlineData(nameof(BooksController.Edit))]
    public void Only_staff_can_change_books(string action)
    {
        var methods = Actions.Where(a => a.DeclaringType == typeof(BooksController) && a.Name == action).ToList();

        Assert.Equal(2, methods.Count);   // the GET and the POST
        Assert.All(methods, m => Assert.Equal(AppRoles.Staff, m.GetCustomAttribute<AuthorizeAttribute>()?.Roles));
    }

    // The attribute can be on the action itself or on its controller.
    private static bool Has<T>(MethodInfo action) where T : Attribute =>
        action.IsDefined(typeof(T)) || action.DeclaringType!.IsDefined(typeof(T));

    private static string Name(MethodInfo action) =>
        $"{action.DeclaringType!.Name.Replace("Controller", "")}.{action.Name}";
}
