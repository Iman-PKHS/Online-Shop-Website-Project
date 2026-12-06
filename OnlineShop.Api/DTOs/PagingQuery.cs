namespace OnlineShop.Api.DTOs;

public class PagingQuery
{
    public static readonly int[] AllowedSizes = { 10, 25, 50 };
    private const int DefaultPageSize = 10;

    private int _page = 1;
    private int _pageSize = DefaultPageSize;

    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value < 1
            ? DefaultPageSize
            : AllowedSizes.OrderBy(s => Math.Abs(s - value)).ThenBy(s => s).First();
    }

    public int Skip => (Page - 1) * PageSize;
}