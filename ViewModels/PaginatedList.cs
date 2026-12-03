namespace GYM.ViewModels
{
    public interface IPaginatedList
    {
        int PageIndex { get; }
        int TotalPages { get; }
        int TotalCount { get; }
        int PageSize { get; }
        bool HasPreviousPage { get; }
        bool HasNextPage { get; }
        int StartItemNumber { get; }
        int EndItemNumber { get; }
    }

    public class PaginatedList<T> : List<T>, IPaginatedList
    {
        public int PageIndex { get; set; }
        public int TotalPages { get; set; }
        public int TotalCount { get; set; }
        public int PageSize { get; set; }

        public bool HasPreviousPage => PageIndex > 1;
        public bool HasNextPage => PageIndex < TotalPages;

        public int StartItemNumber => TotalCount == 0 ? 0 : (PageIndex - 1) * PageSize + 1;
        public int EndItemNumber => Math.Min(PageIndex * PageSize, TotalCount);

        public PaginatedList()
        {
            PageIndex = 1;
            TotalPages = 1;
            PageSize = 10;
        }

        public PaginatedList(IEnumerable<T> items, int count, int pageIndex, int pageSize)
        {
            TotalCount = count;
            PageSize = pageSize < 1 ? 10 : pageSize;
            TotalPages = (int)Math.Ceiling(count / (double)PageSize);
            if (TotalPages < 1) TotalPages = 1;

            if (pageIndex < 1) pageIndex = 1;
            if (pageIndex > TotalPages && TotalPages > 0) pageIndex = TotalPages;
            PageIndex = pageIndex;

            AddRange(items);
        }

        public static PaginatedList<T> Create(IEnumerable<T> source, int pageIndex, int pageSize)
        {
            var sourceList = source as IList<T> ?? source.ToList();
            var count = sourceList.Count;
            pageIndex = pageIndex < 1 ? 1 : pageIndex;
            pageSize = pageSize < 1 ? 10 : pageSize;

            var items = sourceList.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList();
            return new PaginatedList<T>(items, count, pageIndex, pageSize);
        }
    }
}
