using Library.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Library.Data;

public sealed class LibraryDbContext(DbContextOptions<LibraryDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Book> Books => Set<Book>();

    public DbSet<BookCopy> BookCopies => Set<BookCopy>();

    public DbSet<BorrowedBook> BorrowedBooks => Set<BorrowedBook>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Required by the exclusion constraint on borrowed_books (equality on instance_id inside a GiST index).
        modelBuilder.HasPostgresExtension("btree_gist");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LibraryDbContext).Assembly);
    }
}
