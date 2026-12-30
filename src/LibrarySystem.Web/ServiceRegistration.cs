using System.Globalization;
using LibrarySystem.Application.Authors;
using LibrarySystem.Application.Books;
using LibrarySystem.Application.Categories;
using LibrarySystem.Application.Dashboard;
using LibrarySystem.Application.Loans;
using LibrarySystem.Application.Users;
using LibrarySystem.Infrastructure.Identity;
using LibrarySystem.Infrastructure.Persistence;
using LibrarySystem.Infrastructure.Persistence.Repositories;
using LibrarySystem.Web.Identity;
using LibrarySystem.Web.Localization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LibrarySystem.Web;

// The services Program.cs registers, one method per topic.
public static class ServiceRegistration
{
    public static IServiceCollection AddLibraryPages(this IServiceCollection services)
    {
        // Localization: all UI text lives in Resources/SharedResource.<culture>.resx.
        services.AddLocalization(options => options.ResourcesPath = "Resources");

        services.Configure<RequestLocalizationOptions>(options =>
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

        services.AddControllersWithViews()
            .AddViewLocalization()
            // Validation messages and [Display] names are looked up in SharedResource too.
            .AddDataAnnotationsLocalization(options =>
                options.DataAnnotationLocalizerProvider = (type, factory) =>
                    factory.Create(typeof(SharedResource)));
        // The messages MVC writes itself, such as "abc" typed in a number field.
        services.ConfigureOptions<LocalizedModelBindingMessages>();

        return services;
    }

    public static IServiceCollection AddLibraryData(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<LibraryDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("LibraryDb")));

        // When a class asks for the interface on the left, give it the class on the right.
        services.AddScoped<IAuthorRepository, AuthorRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IBookRepository, BookRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ILoanRepository, LoanRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();

        return services;
    }

    public static IServiceCollection AddLibraryServices(this IServiceCollection services)
    {
        services.AddScoped<IAuthorService, AuthorService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IBookService, BookService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ILoanService, LoanService>();
        services.AddScoped<IDashboardService, DashboardService>();

        // The lending limits come from appsettings.json. A value below 1 stops the app at startup.
        services.AddOptions<LoanSettings>()
            .BindConfiguration("Loans")
            .Validate(s => s.MaxActiveLoans > 0 && s.LoanDays > 0, "Loans: MaxActiveLoans and LoanDays must be at least 1.")
            .ValidateOnStart();
        services.AddSingleton(services => services.GetRequiredService<IOptions<LoanSettings>>().Value);
        // The clock. Asking for it instead of using DateTime.UtcNow lets tests set the time.
        services.AddSingleton(TimeProvider.System);

        return services;
    }

    public static IServiceCollection AddLibraryIdentity(this IServiceCollection services)
    {
        // Identity: users and roles are stored in LibraryDbContext (the AspNet* tables).
        services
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
        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.LogoutPath = "/Account/Logout";
            options.AccessDeniedPath = "/Account/AccessDenied";
        });

        // Someone who is already signed in keeps their cookie when an Admin deactivates them
        // or changes their role. This is how often the cookie is checked against the
        // database, so the change reaches them within a minute (the default is 30 minutes).
        services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = TimeSpan.FromMinutes(1));

        return services;
    }
}
