namespace Library.Data.Entities;

/// <summary>
/// A book title. Physical copies of it are represented by <see cref="BookCopy"/>.
/// </summary>
public sealed class Book
{
    public int Id { get; set; }

    public required string Title { get; set; }

    public int PageCount { get; set; }

    public ICollection<BookCopy> Copies { get; set; } = [];
}
