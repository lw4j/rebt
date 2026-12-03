namespace Library.SystemTests;

// The tests own their view of the public HTTP contract instead of referencing the API project.
public sealed record Book(int BookId, string Title, int BorrowCount);

public sealed record Borrower(int UserId, string Name, string Email, int BorrowCount);

public sealed record ReadingPace(int UserId, int BookId, double PagesPerDay);

public sealed record RelatedBook(int BookId, string Title, int BorrowCount);

public sealed record Problem(int Status, string? Title, string? Detail);
