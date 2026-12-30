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

    [Fact]
    public void A_new_loan_is_open_and_due_after_the_loan_days()
    {
        var loan = new Loan(1, "borrower", Now, 14);

        Assert.Equal(Now, loan.BorrowedAtUtc);
        Assert.Equal(Now.AddDays(14), loan.DueAtUtc);
        Assert.Null(loan.ReturnedAtUtc);
    }

    [Fact]
    public void Returning_a_loan_saves_the_return_date()
    {
        var loan = new Loan(1, "borrower", Now, 14);

        loan.Return(Now.AddDays(5));

        Assert.Equal(Now.AddDays(5), loan.ReturnedAtUtc);
    }

    [Fact]
    public void Returning_twice_is_refused_and_keeps_the_first_date()
    {
        var loan = new Loan(1, "borrower", Now, 14);
        loan.Return(Now.AddDays(5));

        var error = Assert.Throws<DomainException>(() => loan.Return(Now.AddDays(6)));

        Assert.Equal("Loan_AlreadyReturned", error.Code);
        Assert.Equal(Now.AddDays(5), loan.ReturnedAtUtc);
    }

    [Fact]
    public void A_loan_is_overdue_only_after_the_due_time()
    {
        var loan = new Loan(1, "borrower", Now, 14);

        Assert.False(loan.IsOverdue(loan.DueAtUtc));
        Assert.True(loan.IsOverdue(loan.DueAtUtc.AddSeconds(1)));
    }

    [Fact]
    public void A_returned_loan_is_never_overdue()
    {
        var loan = new Loan(1, "borrower", Now, 14);

        loan.Return(Now.AddDays(20));

        Assert.False(loan.IsOverdue(Now.AddDays(30)));
    }
}
