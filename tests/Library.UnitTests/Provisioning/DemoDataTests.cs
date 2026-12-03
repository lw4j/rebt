using Library.Provisioning.Seeding;

namespace Library.UnitTests.Provisioning;

/// <summary>
/// The demo dataset backs the system tests, so its invariants are guarded here.
/// </summary>
public class DemoDataTests
{
    private readonly DemoDataSet _data = DemoData.Create();

    [Fact]
    public void Loans_ReferenceExistingUsersAndCopies()
    {
        var userIds = _data.Users.Select(u => u.Id).ToHashSet();
        var copies = _data.Books.SelectMany(b => b.Copies).ToHashSet();

        Assert.All(_data.Loans, loan =>
        {
            Assert.Contains(loan.UserId, userIds);
            Assert.Contains(loan.BookCopy, copies);
        });
    }

    [Fact]
    public void Loans_HaveValidPeriods()
    {
        Assert.All(_data.Loans, l =>
        {
            Assert.Equal(DateTimeKind.Utc, l.BorrowedAt.Kind);
            Assert.True(l.ReturnedAt is null || l.ReturnedAt > l.BorrowedAt);
        });
    }

    [Fact]
    public void Loans_OfTheSameCopy_DoNotOverlap()
    {
        foreach (var copyLoans in _data.Loans.GroupBy(l => l.BookCopy))
        {
            var ordered = copyLoans.OrderBy(l => l.BorrowedAt).ToList();
            for (var i = 1; i < ordered.Count; i++)
            {
                Assert.True(ordered[i - 1].ReturnedAt <= ordered[i].BorrowedAt,
                    $"A copy of book {copyLoans.Key.BookId} is lent out twice at {ordered[i].BorrowedAt:O}.");
            }
        }
    }
}
