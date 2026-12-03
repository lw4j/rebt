namespace Library.Data.Entities;

public sealed class User
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public required string Email { get; set; }

    public ICollection<BorrowedBook> BorrowedBooks { get; set; } = [];
}
