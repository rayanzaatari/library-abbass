using LibrarySystem.Application.Authors;
using LibrarySystem.Application.Books;
using LibrarySystem.Application.Categories;
using LibrarySystem.Application.Dashboard;
using LibrarySystem.Application.Loans;
using LibrarySystem.Application.Users;
using LibrarySystem.Infrastructure.Identity;
using LibrarySystem.Infrastructure.Persistence;
using LibrarySystem.Infrastructure.Persistence.Repositories;
using System.Globalization;
using LibrarySystem.Web;
using LibrarySystem.Web.Identity;
using LibrarySystem.Web.Localization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
var builder = WebApplication.CreateBuilder(args);

// Localization: all UI text lives in Resources/SharedResource.<culture>.resx.
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var supportedCultures = new[] { "en", "ar", "fr" }
        .Select(name => new CultureInfo(name))
        .ToList();

    options.DefaultRequestCulture = new RequestCulture("en");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
    // The default providers already read ?culture=, then the culture cookie,
    // then the browser's Accept-Language header, in that order.
});

// Add services to the container.
builder.Services.AddControllersWithViews()
    .AddViewLocalization()
    // Validation messages and [Display] names are looked up in SharedResource too.
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (type, factory) =>
            factory.Create(typeof(SharedResource)));
// The messages MVC writes itself, such as "abc" typed in a number field.
builder.Services.ConfigureOptions<LocalizedModelBindingMessages>();
builder.Services.AddDbContext<LibraryDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("LibraryDb")));

// When a class asks for the interface on the left, give it the class on the right.
builder.Services.AddScoped<IAuthorRepository, AuthorRepository>();
builder.Services.AddScoped<IAuthorService, AuthorService>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IBookRepository, BookRepository>();
builder.Services.AddScoped<IBookService, BookService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ILoanRepository, LoanRepository>();
builder.Services.AddScoped<ILoanService, LoanService>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
// The lending limits come from appsettings.json. A value below 1 stops the app at startup.
builder.Services.AddOptions<LoanSettings>()
    .BindConfiguration("Loans")
    .Validate(s => s.MaxActiveLoans > 0 && s.LoanDays > 0, "Loans: MaxActiveLoans and LoanDays must be at least 1.")
    .ValidateOnStart();
builder.Services.AddSingleton(services => services.GetRequiredService<IOptions<LoanSettings>>().Value);
// The clock. Asking for it instead of using DateTime.UtcNow lets tests set the time.
builder.Services.AddSingleton(TimeProvider.System);

// Identity: users and roles are stored in LibraryDbContext (the AspNet* tables).
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<LibraryDbContext>()
    .AddDefaultTokenProviders()
    // Identity's own messages (password rules, duplicate email...) come from SharedResource.
    .AddErrorDescriber<LocalizedIdentityErrorDescriber>();

// Where the sign-in cookie sends people who are not signed in or not allowed.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Someone who is already signed in keeps their cookie when an Admin deactivates them
// or changes their role. This is how often the cookie is checked against the
// database, so the change reaches them within a minute (the default is 30 minutes).
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

var app = builder.Build();

// Create the roles and the first Admin before the app takes requests.
using (var scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");

app.UseHttpsRedirection();

// Pick the culture for this request before anything renders text.
app.UseRequestLocalization();

app.UseRouting();

// Authentication (who are you?) must come before authorization (are you allowed?).
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
