using LibrarySystem.Infrastructure.Identity;
using LibrarySystem.Infrastructure.Persistence;
using LibrarySystem.Web;

var builder = WebApplication.CreateBuilder(args);

// Each method is in ServiceRegistration.cs.
builder.Services
    .AddLibraryPages()
    .AddLibraryData(builder.Configuration)
    .AddLibraryServices()
    .AddLibraryIdentity();

var app = builder.Build();

// Create the roles and the first Admin before the app takes requests.
using (var scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(scope.ServiceProvider);

    // Example books and loans, never on a real server. See "Demo data" in the README.
    if (app.Environment.IsDevelopment()) await DemoDataSeeder.SeedAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // Tells browsers to use only HTTPS for this site for the next 30 days.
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
