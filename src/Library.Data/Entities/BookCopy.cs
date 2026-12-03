namespace Library.Data.Entities;

/// <summary>
/// A physical copy of a <see cref="Book"/>, identified by (<see cref="BookId"/>, <see cref="InstanceId"/>).
/// </summary>
public sealed class BookCopy
{
    public int InstanceId { get; set; }
    
    public int BookId { get; set; }

    public Book Book { get; set; } = null!;

    public ICollection<BorrowedBook> BorrowedBooks { get; set; } = new List<BorrowedBook>();
}
