namespace Library.Service.Insights;

/// <summary>
/// Thrown when an entity referenced by a query does not exist.
/// </summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>
/// Thrown when query arguments are invalid.
/// </summary>
public sealed class InvalidQueryException(string message) : Exception(message);
