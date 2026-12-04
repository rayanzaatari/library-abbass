using LibrarySystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibrarySystem.Infrastructure.Persistence.Configurations;

public class BookConfiguration : IEntityTypeConfiguration<Books>
{
    public void Configure(EntityTypeBuilder<Books> builder )
    {
        builder.Property(b => b.Isbn).HasMaxLength(20).IsRequired();
        builder.HasIndex(b => b.Isbn).IsUnique();
        builder.Property(b => b.Title).HasMaxLength(200).IsRequired();
        builder.Property(b => b.RowVersion).IsRowVersion();
        builder.HasOne(b => b.Author).WithMany().HasForeignKey(b => b.AuthorId)
               .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.Category).WithMany().HasForeignKey(b => b.CategoryId)
               .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Books_Copies", "[AvailableCopies] >= 0 AND [AvailableCopies] <= [TotalCopies]"));
    }
}
