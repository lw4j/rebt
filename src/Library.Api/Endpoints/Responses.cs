namespace Library.Api.Endpoints;

public sealed record MostBorrowedBookResponse(int BookId, string Title, int BorrowCount);

public sealed record TopBorrowerResponse(int UserId, string Name, string Email, int BorrowCount);

public sealed record ReadingPaceResponse(int UserId, int BookId, double PagesPerDay);

public sealed record AlsoBorrowedBookResponse(int BookId, string Title, int BorrowCount);
