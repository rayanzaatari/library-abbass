using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Tests.Loans;

public class LoanTests
{
    private static readonly DateTime Now = new(2027, 1, 4, 9, 30, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void A_loan_of_less_than_one_day_is_refused(int loanDays)
    {
        var error = Assert.Throws<DomainException>(() => new Loan(1, "borrower", Now, loanDays));

        Assert.Equal("Loan_DaysMustBePositive", error.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public void A_loan_without_a_borrower_is_refused(string? borrowerId)
    {
        var error = Assert.Throws<DomainException>(() => new Loan(1, borrowerId!, Now, 14));

        Assert.Equal("Loan_BorrowerRequired", error.Code);
    }
}
