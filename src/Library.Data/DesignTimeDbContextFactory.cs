using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Library.Data;

/// <summary>
/// Used by <c>dotnet ef</c> to create the context without starting the application.
/// The connection string is a placeholder: generating migrations does not connect to the database.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<LibraryDbContext>
{
    public LibraryDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseLibraryDatabase("Host=localhost;Database=library")
            .Options;

        return new LibraryDbContext(options);
    }
}
