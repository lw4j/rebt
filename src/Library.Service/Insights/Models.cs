namespace Library.Service.Insights;

public sealed record BookBorrowCount(int BookId, string Title, int BorrowCount);

public sealed record UserBorrowCount(int UserId, string Name, string Email, int BorrowCount);

public sealed record ReadingPace(int UserId, int BookId, double PagesPerDay);

public sealed record CoBorrowedBookCount(int BookId, string Title, int BorrowCount);
