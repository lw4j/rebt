using Library.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Data.Configurations;

internal sealed class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("ck_books_page_count_positive", "page_count > 0");
            t.HasCheckConstraint("ck_books_title_not_blank", @"title ~ '\S'");
        });

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Title).HasMaxLength(500);
    }
}
