using LibrarySystem.Domain.Entities;
using LibrarySystem.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibrarySystem.Infrastructure.Persistence.Configurations;

public class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.Property(l => l.BorrowerId).HasMaxLength(450).IsRequired();
        builder.HasOne(l => l.Book).WithMany().HasForeignKey(l => l.BookId)
            .OnDelete(DeleteBehavior.Restrict);

        // Link each loan to the user who borrowed it (AspNetUsers table).
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(l => l.BorrowerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(l => l.BorrowerId);

        // A borrower can have only one open loan of a book. Returned loans don't count.
        builder.HasIndex(l => new { l.BorrowerId, l.BookId })
            .IsUnique()
            .HasFilter("[ReturnedAtUtc] IS NULL");
    }
}
