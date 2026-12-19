namespace BuildingBlocks.Application.Queries;

public sealed record PageRequest
{
	public const int DefaultPageSize = 20;
	public const int MaxPageSize = 100;

	public PageRequest(
		int page = 1,
		int pageSize = DefaultPageSize)
	{
		if (page < 1)
			throw new ArgumentOutOfRangeException(
				nameof(page),
				"Page must be 1 or greater.");

		if (pageSize is < 1 or > MaxPageSize)
			throw new ArgumentOutOfRangeException(
				nameof(pageSize),
				$"Page size must be between 1 and {MaxPageSize}.");

		Page = page;
		PageSize = pageSize;
	}

	public int Page { get; }

	public int PageSize { get; }

	public int Skip => (Page - 1) * PageSize;
}
