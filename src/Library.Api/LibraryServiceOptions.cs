namespace Library.Api;

public sealed class LibraryServiceOptions
{
    public const string SectionName = "LibraryService";

    /// <summary>
    /// Base address of the gRPC service layer, e.g. <c>http://localhost:5101</c>.
    /// </summary>
    public Uri? Address { get; set; }

    /// <summary>
    /// Deadline applied to service layer calls that do not set one explicitly.
    /// </summary>
    public TimeSpan UpstreamCallTimeout { get; set; } = TimeSpan.FromSeconds(5);
}
