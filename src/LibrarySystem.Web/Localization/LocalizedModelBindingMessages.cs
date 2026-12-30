using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace LibrarySystem.Web.Localization;

// The [Required] and [Range] messages come from our view models. These ones come from
// MVC itself, when it can't turn the text from a form into the type we asked for
// (for example "abc" in a number field). Without this class they are always in English.
public class LocalizedModelBindingMessages(IStringLocalizer<SharedResource> localizer) : IConfigureOptions<MvcOptions>
{
    public void Configure(MvcOptions options)
    {
        var messages = options.ModelBindingMessageProvider;

        // Each function runs when the error happens, so it uses the language of that request.
        messages.SetAttemptedValueIsInvalidAccessor((_, field) => localizer["Validation_NotValid", field]);
        messages.SetUnknownValueIsInvalidAccessor(field => localizer["Validation_NotValid", field]);
        messages.SetValueMustBeANumberAccessor(field => localizer["Validation_Number", field]);
        messages.SetValueMustNotBeNullAccessor(_ => localizer["Validation_ValueRequired"]);
        messages.SetMissingBindRequiredValueAccessor(field => localizer["Validation_Required", field]);
        messages.SetMissingKeyOrValueAccessor(() => localizer["Validation_ValueRequired"]);
        messages.SetMissingRequestBodyRequiredValueAccessor(() => localizer["Validation_ValueRequired"]);
        messages.SetValueIsInvalidAccessor(_ => localizer["Validation_ValueNotValid"]);

        // The same messages for a value that has no field name.
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => localizer["Validation_ValueNotValid"]);
        messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => localizer["Validation_ValueNotValid"]);
        messages.SetNonPropertyValueMustBeANumberAccessor(() => localizer["Validation_ValueNotValid"]);
    }
}
