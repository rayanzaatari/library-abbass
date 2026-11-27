List<LibraryItem> items = [new PrintedBook("Clean Code"), new Magazine("Tech Monthly"), new Dvd("Dvd")];

foreach (var item in items)
    Console.WriteLine($"{item.Title}: {item.LoanDays} days");

public abstract class  LibraryItem(string title)
{
    public string Title { get; } = title;
    public abstract int LoanDays { get;}
}

public class  PrintedBook(string title) : LibraryItem(title)
{
    public override int LoanDays => 14;
}

public class Magazine(string title) : LibraryItem(title)
{
    public override int LoanDays => 7;
}

public class Dvd(string title) : LibraryItem(title)
{
    public override int LoanDays => 3;
}

