using System.Collections.ObjectModel;

namespace Platform.Wpf
{
    /// <summary>
    /// 一次分页取数的结果：当前页内容 + 满足条件的总条数（数据库分页时由查询方给出）
    /// </summary>
    public sealed record PageResult<T>(IReadOnlyList<T> Items, int TotalCount);

    /// <summary>
    /// 通用分页：对外只暴露当前页的 <see cref="Items"/> 与分页状态/命令，翻页、页码窗口、 每页条数、越界夹取都由这里统一处理。数据来源有两种模式：
    /// <list type="bullet">
    /// <item>内存模式： <see cref="SetSource"/> 持有全量数据，在本地切片；</item>
    /// <item>取页模式： <see cref="SetPageLoader"/> 每次翻页向数据库等外部源要一页。</item>
    /// </list>
    /// </summary>
    public sealed class PagedListViewModel<T> : BindableBase
    {
        // 内存模式的数据源；取页模式下不使用
        private readonly List<T> _source = new();

        // 当前页的原始数据（不含未保存行），用于增量重绘 Items
        private readonly List<T> _pageItems = new();

        // 未保存的新增行：数据库查询不会返回它们，固定显示在当前页最前面
        private readonly List<T> _pending = new();

        // 取页模式：第几页、一页多少条 → 一页数据 + 总条数
        private Func<int, int, Task<PageResult<T>>>? _pageLoader;

        private int _pageSize = 10;
        private int _totalCount;
        private int _totalPages = 1;
        private int _pageIndex = 1;
        private int _jumpPage = 1;
        private bool _isLoading;

        // 连续翻页时只采用最后一次请求的结果，丢弃先发后至的旧响应
        private int _loadVersion;

        public PagedListViewModel()
        {
            FirstPageCommand = new AsyncDelegateCommand(() => ReloadAsync(1), () => PageIndex > 1)
                .ObservesProperty(() => PageIndex);
            PrevPageCommand = new AsyncDelegateCommand(() => ReloadAsync(PageIndex - 1), () => PageIndex > 1)
                .ObservesProperty(() => PageIndex);
            NextPageCommand = new AsyncDelegateCommand(() => ReloadAsync(PageIndex + 1), () => PageIndex < TotalPages)
                .ObservesProperty(() => PageIndex)
                .ObservesProperty(() => TotalPages);
            LastPageCommand = new AsyncDelegateCommand(() => ReloadAsync(TotalPages), () => PageIndex < TotalPages)
                .ObservesProperty(() => PageIndex)
                .ObservesProperty(() => TotalPages);
            GoToPageCommand = new AsyncDelegateCommand<PageItem>(item =>
                item is null ? Task.CompletedTask : ReloadAsync(item.Number));
            JumpPageCommand = new AsyncDelegateCommand(() => ReloadAsync(JumpPage));
        }

        /// <summary>
        /// 当前页的数据，直接绑定给表格
        /// </summary>
        public ObservableCollection<T> Items { get; } = new();

        /// <summary>
        /// 页码按钮窗口（最多 5 个），由分页状态自动生成
        /// </summary>
        public ObservableCollection<PageItem> PageNumbers { get; } = new();

        public int[] PageSizeOptions { get; } = { 10, 20, 50, 100 };

        public int TotalCount
        {
            get => _totalCount;
            private set => SetProperty(ref _totalCount, value);
        }

        public int TotalPages
        {
            get => _totalPages;
            private set => SetProperty(ref _totalPages, value);
        }

        public int PageIndex
        {
            get => _pageIndex;
            private set => SetProperty(ref _pageIndex, value);
        }

        /// <summary>
        /// “前往 N 页”输入框，执行跳转后回写为当前页
        /// </summary>
        public int JumpPage
        {
            get => _jumpPage;
            set => SetProperty(ref _jumpPage, value);
        }

        public int PageSize
        {
            get => _pageSize;
            set
            {
                if (value <= 0 || value == _pageSize)
                    return;

                if (SetProperty(ref _pageSize, value))
                    _ = ReloadAsync(1);
            }
        }

        /// <summary>
        /// 是否正在取数（取页模式下可用来提示/禁用操作）
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            private set => SetProperty(ref _isLoading, value);
        }

        /// <summary>
        /// 当前是否为内存分页（ <see cref="SetPageLoader"/> 未设置）
        /// </summary>
        public bool IsMemoryMode => _pageLoader is null;

        public AsyncDelegateCommand FirstPageCommand { get; }
        public AsyncDelegateCommand PrevPageCommand { get; }
        public AsyncDelegateCommand NextPageCommand { get; }
        public AsyncDelegateCommand LastPageCommand { get; }
        public AsyncDelegateCommand<PageItem> GoToPageCommand { get; }
        public AsyncDelegateCommand JumpPageCommand { get; }

        /// <summary>
        /// 切换为内存模式：替换整份数据并回到第一页（首次加载、查询后使用）
        /// </summary>
        public void SetSource(IEnumerable<T> items)
        {
            _pageLoader = null;
            _source.Clear();
            _source.AddRange(items);
            _ = ReloadAsync(1);
        }

        /// <summary>
        /// 切换为取页模式：每次翻页调用 <paramref name="loader"/>(页码, 每页条数)， 并回到第一页。数据库分页时在这里接仓储的分页查询。
        /// </summary>
        public void SetPageLoader(Func<int, int, Task<PageResult<T>>> loader)
        {
            _pageLoader = loader ?? throw new ArgumentNullException(nameof(loader));
            _source.Clear();
            _ = ReloadAsync(1);
        }

        /// <summary>
        /// 新增到内存数据源最前面并回到第一页，让新行立即可见（仅内存模式）
        /// </summary>
        public void Add(T item)
        {
            EnsureMemoryMode(nameof(Add));
            _source.Insert(0, item);
            _ = ReloadAsync(1);
        }

        /// <summary>
        /// 从内存数据源删除并停留在当前页，页码越界时自动回退（仅内存模式）
        /// </summary>
        public bool Remove(T item)
        {
            EnsureMemoryMode(nameof(Remove));
            if (!_source.Remove(item))
                return false;

            _ = ReloadAsync(PageIndex);
            return true;
        }

        /// <summary>
        /// 批量删除后只刷新一次（仅内存模式）
        /// </summary>
        public void RemoveRange(IEnumerable<T> items)
        {
            EnsureMemoryMode(nameof(RemoveRange));
            var removed = false;
            foreach (var item in items)
                removed |= _source.Remove(item);

            if (removed)
                _ = ReloadAsync(PageIndex);
        }

        /// <summary>
        /// 新增一条未保存的行，固定显示在当前页最前面。取页模式下分页查询不会返回未保存的行， 用它保证“新增后立即可见”；保存成功后由调用方 <see cref="ClearPending"/>。
        /// </summary>
        public void AddPending(T item)
        {
            _pending.Insert(0, item);
            RebuildItems();
        }

        /// <summary>
        /// 移除一条未保存的行（当前页显示随之更新）
        /// </summary>
        public bool RemovePending(T item)
        {
            if (!_pending.Remove(item))
                return false;

            RebuildItems();
            return true;
        }

        /// <summary>
        /// 清空所有未保存的行（保存成功后、重新查询前调用）
        /// </summary>
        public void ClearPending()
        {
            if (_pending.Count == 0)
                return;

            _pending.Clear();
            RebuildItems();
        }

        /// <summary>
        /// 重新加载指定页；页码会被夹在 1..TotalPages 之间
        /// </summary>
        public async Task ReloadAsync(int page)
        {
            var version = ++_loadVersion;
            IsLoading = true;
            try
            {
                if (_pageLoader is null)
                {
                    var memoryPage = ClampPage(page, _source.Count);
                    ApplyPage(memoryPage, _source.Skip((memoryPage - 1) * PageSize).Take(PageSize), _source.Count);
                    return;
                }

                var requested = Math.Max(1, page);
                var result = await _pageLoader(requested, PageSize);
                if (version != _loadVersion)
                    return;

                var actualPage = ClampPage(requested, result.TotalCount);
                if (actualPage != requested)
                {
                    // 请求页超出总页数（如删除后页数变少）：夹取后重新取一次
                    result = await _pageLoader(actualPage, PageSize);
                    if (version != _loadVersion)
                        return;

                    actualPage = ClampPage(actualPage, result.TotalCount);
                }

                ApplyPage(actualPage, result.Items, result.TotalCount);
            }
            finally
            {
                if (version == _loadVersion)
                    IsLoading = false;
            }
        }

        /// <summary>
        /// 按当前页重新取数（保存、删除等数据变化后调用）
        /// </summary>
        public Task RefreshAsync() => ReloadAsync(PageIndex);

        private void ApplyPage(int page, IEnumerable<T> items, int totalCount)
        {
            TotalCount = totalCount;
            TotalPages = PageCountOf(totalCount);
            PageIndex = Math.Clamp(page, 1, TotalPages);

            _pageItems.Clear();
            _pageItems.AddRange(items);
            RebuildItems();

            RebuildPageNumbers();
            JumpPage = PageIndex;
        }

        /// <summary>
        /// 按「未保存行 + 当前页数据」重绘表格集合
        /// </summary>
        private void RebuildItems()
        {
            Items.Clear();
            foreach (var item in _pending)
                Items.Add(item);
            foreach (var item in _pageItems)
                Items.Add(item);
        }

        private int ClampPage(int page, int totalCount)
            => Math.Clamp(page, 1, PageCountOf(totalCount));

        private int PageCountOf(int totalCount)
            => Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));

        private void EnsureMemoryMode(string operation)
        {
            if (!IsMemoryMode)
                throw new InvalidOperationException(
                    $"当前为数据库取页模式，{operation} 不会同步到外部数据源；请在保存后调用 {nameof(RefreshAsync)}。");
        }

        private void RebuildPageNumbers()
        {
            const int maxButtons = 5;
            var start = Math.Max(1, PageIndex - maxButtons / 2);
            var end = Math.Min(TotalPages, start + maxButtons - 1);
            start = Math.Max(1, end - maxButtons + 1);

            PageNumbers.Clear();
            for (var number = start; number <= end; number++)
                PageNumbers.Add(new PageItem { Number = number, IsCurrent = number == PageIndex });
        }
    }

    /// <summary>
    /// 分页按钮上的一个页码
    /// </summary>
    public sealed class PageItem
    {
        public int Number { get; init; }

        public bool IsCurrent { get; init; }
    }
}