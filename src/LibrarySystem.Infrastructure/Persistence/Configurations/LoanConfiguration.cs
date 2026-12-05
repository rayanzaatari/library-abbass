using LibrarySystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibrarySystem.Infrastructure.Persistence.Configurations;

public class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.Property(l => l.BorrowerId).HasMaxLength(450).IsRequired();
        builder.HasOne(l => l.Books).WithMany().HasForeignKey(l => l.BookId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(l => l.BorrowerId);
    }
}
