using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;

namespace LibrarySystem.Web.Identity;

/// <summary>
/// Identity builds its error messages here. Each override keeps Identity's error code
/// and reads the text from SharedResource under "Identity_" + code, so the messages
/// shown on Register follow the user's language. Codes not overridden keep the
/// English text from the base class.
/// </summary>
public class LocalizedIdentityErrorDescriber(IStringLocalizer<SharedResource> localizer)
    : IdentityErrorDescriber
{
    private IdentityError Localized(string code, params object[] arguments) => new()
    {
        Code = code,
        Description = localizer[$"Identity_{code}", arguments]
    };

    public override IdentityError DefaultError()
        => Localized(nameof(DefaultError));

    public override IdentityError DuplicateEmail(string email)
        => Localized(nameof(DuplicateEmail), email);

    public override IdentityError DuplicateUserName(string userName)
        => Localized(nameof(DuplicateUserName), userName);

    public override IdentityError InvalidEmail(string? email)
        => Localized(nameof(InvalidEmail), email ?? string.Empty);

    public override IdentityError InvalidUserName(string? userName)
        => Localized(nameof(InvalidUserName), userName ?? string.Empty);

    public override IdentityError PasswordMismatch()
        => Localized(nameof(PasswordMismatch));

    public override IdentityError PasswordTooShort(int length)
        => Localized(nameof(PasswordTooShort), length);

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars)
        => Localized(nameof(PasswordRequiresUniqueChars), uniqueChars);

    public override IdentityError PasswordRequiresNonAlphanumeric()
        => Localized(nameof(PasswordRequiresNonAlphanumeric));

    public override IdentityError PasswordRequiresDigit()
        => Localized(nameof(PasswordRequiresDigit));

    public override IdentityError PasswordRequiresLower()
        => Localized(nameof(PasswordRequiresLower));

    public override IdentityError PasswordRequiresUpper()
        => Localized(nameof(PasswordRequiresUpper));
}
