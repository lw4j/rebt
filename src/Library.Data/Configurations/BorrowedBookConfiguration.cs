using Library.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Data.Configurations;

internal sealed class BorrowedBookConfiguration : IEntityTypeConfiguration<BorrowedBook>
{
    // Loan periods of the same copy must not overlap. EF cannot model exclusion constraints, so
    // ex_borrowed_books_no_overlapping_loans is created with raw SQL in the InitialCreate migration:
    //     migrationBuilder.Sql(
    //         """
    //         ALTER TABLE borrowed_books
    //             ADD CONSTRAINT ex_borrowed_books_no_overlapping_loans
    //             EXCLUDE USING gist (instance_id WITH =, tstzrange(borrowed_at, returned_at, '[)') WITH &&);
    //         """);
    // An open loan (returned_at NULL) extends to infinity; '[)' allows re-borrowing at the return instant.
    public void Configure(EntityTypeBuilder<BorrowedBook> builder)
    {
        builder.ToTable("borrowed_books", t => t.HasCheckConstraint(
            "ck_borrowed_books_returned_after_borrowed",
            "returned_at IS NULL OR returned_at > borrowed_at"));

        builder.HasKey(b => new { b.BorrowEventId });

        builder.HasOne(b => b.User)
            .WithMany(u => u.BorrowedBooks)
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(b => b.BookCopy)
            .WithMany(c => c.BorrowedBooks)
            .HasForeignKey(b => new { b.InstanceId })
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(b => new { b.UserId });
        builder.HasIndex(b => new { b.InstanceId });
        builder.HasIndex(b => b.BorrowedAt);
    }
}
