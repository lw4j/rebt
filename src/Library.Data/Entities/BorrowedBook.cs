namespace Library.Data.Entities;

/// <summary>
/// A single loan of a book copy to a user. <see cref="BorrowEventId"/> distinguishes repeated loans
/// of the same copy by the same user. All timestamps are UTC.
/// </summary>
public sealed class BorrowedBook
{
    public int BorrowEventId { get; set; }
    
    public int UserId { get; set; }

    public int InstanceId { get; set; }

    public DateTime BorrowedAt { get; set; }

    /// <summary>
    /// <c>null</c> while the copy has not been returned yet.
    /// </summary>
    public DateTime? ReturnedAt { get; set; }

    public User User { get; set; } = null!;

    public BookCopy BookCopy { get; set; } = null!;
}
