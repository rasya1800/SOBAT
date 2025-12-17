public class PagedResult<T>
{
    public int Total { get; }
    public int Page { get; }
    public int PageSize { get; }
    public List<T> Items { get; }

    public PagedResult(int total, int page, int pageSize, List<T> items)
    {
        Total = total;
        Page = page;
        PageSize = pageSize;
        Items = items;
    }
}
