namespace LibrarySystem.Application.Loans;

// The lending limits. Program.cs fills them from the "Loans" section of appsettings.json.
public class LoanSettings
{
    public int MaxActiveLoans { get; set; } = 3;
    public int LoanDays { get; set; } = 14;
}
