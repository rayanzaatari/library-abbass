using System.Globalization;
using LibrarySystem.Web;
using LibrarySystem.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace LibrarySystem.Tests.Localization;

public class ModelBindingMessagesTests
{
    [Theory]
    [InlineData("en", "The Quantity field is not valid.")]
    [InlineData("fr", "La valeur du champ Quantity n'est pas valide.")]
    [InlineData("ar", "قيمة حقل Quantity غير صالحة.")]
    public void Text_in_a_number_field_gives_a_message_in_the_current_language(string culture, string expected)
    {
        using var services = new ServiceCollection()
            .AddLogging()
            .AddLocalization(options => options.ResourcesPath = "Resources")
            .BuildServiceProvider();
        var options = new MvcOptions();
        new LocalizedModelBindingMessages(services.GetRequiredService<IStringLocalizer<SharedResource>>()).Configure(options);

        var before = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            Assert.Equal(expected, options.ModelBindingMessageProvider.AttemptedValueIsInvalidAccessor("abc", "Quantity"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }
}
