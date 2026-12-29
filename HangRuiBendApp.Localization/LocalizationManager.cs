using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace HangRuiBendApp.Localization;

/// <summary>
/// 全局界面本地化管理器：自动拦截所有已加载控件的文本属性，
/// 在语言切换或动态文本变化时实时应用中文/英文显示。
/// </summary>
public static class LocalizationManager
{
    /// <summary>当前本地化服务。</summary>
    private static ILocalizationService? _service;

    /// <summary>已注册的控件属性状态集合（弱引用，避免泄漏）。</summary>
    private static readonly List<WeakReference<PropertyState>> _states = new();

    /// <summary>每个对象及其属性对应的状态表。</summary>
    private static readonly ConditionalWeakTable<DependencyObject, Dictionary<DependencyProperty, PropertyState>> StateTable = new();

    /// <summary>窗口延迟扫描状态表。</summary>
    private static readonly ConditionalWeakTable<Window, WindowScanState> WindowScans = new();

    /// <summary>独立可视化根（如下拉框弹出层）的扫描状态表。</summary>
    private static readonly ConditionalWeakTable<FrameworkElement, WindowScanState> RootScans = new();

    /// <summary>下拉框展开监听状态表。</summary>
    private static readonly ConditionalWeakTable<ComboBox, WindowScanState> ComboBoxHooks = new();

    /// <summary>是否已注册全局加载事件处理器。</summary>
    private static bool _hooked;

    /// <summary>
    /// 不翻译附加属性：标记为 True 的元素及其子树不参与本地化翻译。
    /// 用于数据库内容等业务数据，确保按原始值正常显示。
    /// </summary>
    public static readonly DependencyProperty SkipTranslationProperty = DependencyProperty.RegisterAttached(
        "SkipTranslation",
        typeof(bool),
        typeof(LocalizationManager),
        new PropertyMetadata(false));

    /// <summary>设置元素是否跳过翻译。</summary>
    /// <param name="element">目标元素。</param>
    /// <param name="value">是否跳过。</param>
    public static void SetSkipTranslation(DependencyObject element, bool value) =>
        element.SetValue(SkipTranslationProperty, value);

    /// <summary>获取元素是否跳过翻译。</summary>
    /// <param name="element">目标元素。</param>
    /// <returns>跳过翻译返回 true。</returns>
    public static bool GetSkipTranslation(DependencyObject element) =>
        (bool)element.GetValue(SkipTranslationProperty);

    /// <summary>
    /// 单元格翻译开关附加属性：DataGridCell 默认跳过翻译，
    /// 仅当单元格通过 CellStyle 显式标记为 True 时，才对受控词表内容进行翻译。
    /// </summary>
    public static readonly DependencyProperty TranslateCellProperty =
        DependencyProperty.RegisterAttached("TranslateCell",
            typeof(bool), typeof(LocalizationManager), new PropertyMetadata(false));

    /// <summary>设置单元格是否参与翻译。</summary>
    /// <param name="element">单元格元素。</param>
    /// <param name="value">是否翻译。</param>
    public static void SetTranslateCell(DependencyObject element, bool value) =>
        element.SetValue(TranslateCellProperty, value);

    /// <summary>获取单元格是否参与翻译。</summary>
    /// <param name="element">单元格元素。</param>
    /// <returns>翻译返回 true。</returns>
    public static bool GetTranslateCell(DependencyObject element) =>
        (bool)element.GetValue(TranslateCellProperty);

    /// <summary>
    /// 消息单元格附加属性：用于日志正文、报警描述等结构化消息列。
    /// 仅翻译句子模板并保留参数原值，不使用词汇表兜底。
    /// </summary>
    public static readonly DependencyProperty TranslateMessageCellProperty =
        DependencyProperty.RegisterAttached("TranslateMessageCell",
            typeof(bool), typeof(LocalizationManager), new PropertyMetadata(false));

    /// <summary>设置单元格是否按消息模板模式翻译。</summary>
    /// <param name="element">单元格元素。</param>
    /// <param name="value">是否按消息模式翻译。</param>
    public static void SetTranslateMessageCell(DependencyObject element, bool value) =>
        element.SetValue(TranslateMessageCellProperty, value);

    /// <summary>获取单元格是否按消息模板模式翻译。</summary>
    /// <param name="element">单元格元素。</param>
    /// <returns>消息模式返回 true。</returns>
    public static bool GetTranslateMessageCell(DependencyObject element) =>
        (bool)element.GetValue(TranslateMessageCellProperty);

    /// <summary>初始化本地化管理器并应用当前语言。</summary>
    /// <param name="service">本地化服务。</param>
    public static void Initialize(ILocalizationService service)
    {
        if (_service is not null)
        {
            _service.LanguageChanged -= OnLanguageChanged;
        }

        _service = service;
        _service.LanguageChanged += OnLanguageChanged;

        if (!_hooked)
        {
            EventManager.RegisterClassHandler(
                typeof(FrameworkElement),
                FrameworkElement.LoadedEvent,
                new RoutedEventHandler(OnFrameworkElementLoaded));
            _hooked = true;
        }

        ApplyLanguageToAllStates();
    }

    /// <summary>
    /// 重新扫描当前已加载窗口并应用语言；用于动态增删控件后立即刷新文本。
    /// </summary>
    public static void Refresh()
    {
        if (Application.Current is null)
        {
            return;
        }

        foreach (Window window in Application.Current.Windows)
        {
            TrackTree(window);
        }

        ApplyLanguageToAllStates();
    }

    /// <summary>翻译指定文本（用于代码中直接弹出的对话框等非控件文本）。</summary>
    /// <param name="text">英文源文本。</param>
    /// <returns>当前语言文本。</returns>
    public static string Translate(string text)
    {
        return _service?.Translate(text) ?? text;
    }

    /// <summary>控件加载回调：注册该控件需要翻译的属性。</summary>
    /// <param name="sender">控件。</param>
    /// <param name="e">事件参数。</param>
    private static void OnFrameworkElementLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement element || GetSkipTranslation(element))
        {
            return;
        }

        TrackElement(element);

        if (element is Window window)
        {
            TrackTree(window);
            HookWindow(window);
        }
    }

    /// <summary>为窗口挂接布局变化扫描，捕获动态创建的列表行、下拉项和新页面控件。</summary>
    /// <param name="window">窗口。</param>
    private static void HookWindow(Window window)
    {
        var state = WindowScans.GetOrCreateValue(window);
        if (state.Hooked)
        {
            return;
        }

        state.Hooked = true;
        window.LayoutUpdated += (_, _) => ScheduleWindowScan(window);
    }

    /// <summary>调度一次窗口可视化树扫描。</summary>
    /// <param name="window">窗口。</param>
    private static void ScheduleWindowScan(Window window)
    {
        var state = WindowScans.GetOrCreateValue(window);
        if (state.Pending)
        {
            return;
        }

        state.Pending = true;
        var dispatcher = window.Dispatcher;
        dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() =>
        {
            state.Pending = false;
            TrackTree(window);
        }));
    }

    /// <summary>递归注册可视化树中所有控件的可翻译属性。</summary>
    /// <param name="root">根元素。</param>
    private static void TrackTree(DependencyObject root)
    {
        if (root is FrameworkElement element)
        {
            if (GetSkipTranslation(element))
            {
                return;
            }

            TrackElement(element);
        }

        var childCount = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < childCount; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is not null)
            {
                TrackTree(child);
            }
        }
    }

    /// <summary>注册单个控件的可翻译属性。</summary>
    /// <param name="element">控件。</param>
    private static void TrackElement(FrameworkElement element)
    {
        if (HasSkipTranslationAncestor(element))
        {
            return;
        }

        switch (element)
        {
            case TextBlock textBlock:
                Track(
                    textBlock,
                    TextBlock.TextProperty,
                    typeof(TextBlock),
                    textBlock.Text,
                    HasMessageModeAncestor(textBlock));
                break;
            case Window window:
                Track(window, Window.TitleProperty, typeof(Window), window.Title);
                break;
        }

        if (element is ContentControl contentControl && contentControl.Content is string or null)
        {
            Track(contentControl, ContentControl.ContentProperty, typeof(ContentControl), contentControl.Content as string);
        }

        if (element is HeaderedContentControl headeredContentControl && headeredContentControl.Header is string or null)
        {
            Track(headeredContentControl, HeaderedContentControl.HeaderProperty, typeof(HeaderedContentControl), headeredContentControl.Header as string);
        }

        if (element is HeaderedItemsControl headeredItemsControl && headeredItemsControl.Header is string or null)
        {
            Track(headeredItemsControl, HeaderedItemsControl.HeaderProperty, typeof(HeaderedItemsControl), headeredItemsControl.Header as string);
        }

        if (element.ToolTip is string toolTip)
        {
            Track(element, FrameworkElement.ToolTipProperty, typeof(FrameworkElement), toolTip);
        }

        if (element is DataGrid dataGrid)
        {
            foreach (var column in dataGrid.Columns)
            {
                Track(
                    column,
                    DataGridColumn.HeaderProperty,
                    typeof(DataGridColumn),
                    column.Header as string);
            }
        }

        if (element is ComboBox comboBox)
        {
            HookComboBox(comboBox);
        }
    }

    /// <summary>
    /// 检查元素自身或祖先是否标记了跳过翻译。
    /// </summary>
    /// <param name="element">元素。</param>
    /// <returns>需要跳过返回 true。</returns>
    private static bool HasSkipTranslationAncestor(DependencyObject element)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (GetSkipTranslation(current))
            {
                return true;
            }

            // DataGrid 单元格默认保持原值（业务数据不翻译）；
            // 仅显式标记 TranslateCell / TranslateMessageCell 的列参与翻译。表头由 DataGridColumn 单独注册。
            if (current is DataGridCell
                && !GetTranslateCell(current)
                && !GetTranslateMessageCell(current))
            {
                return true;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return false;
    }

    /// <summary>检查元素自身或祖先是否标记为消息模板模式。</summary>
    private static bool HasMessageModeAncestor(DependencyObject element)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (GetTranslateMessageCell(current))
            {
                return true;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return false;
    }

    /// <summary>监听下拉框展开，扫描并跟踪独立弹出层中的选项。</summary>
    /// <param name="comboBox">下拉框。</param>
    private static void HookComboBox(ComboBox comboBox)
    {
        var state = ComboBoxHooks.GetOrCreateValue(comboBox);
        if (state.Hooked)
        {
            return;
        }

        state.Hooked = true;
        comboBox.DropDownOpened += (_, _) =>
        {
            var popup = comboBox.Template?.FindName("PART_Popup", comboBox) as Popup
                        ?? FindVisualDescendant<Popup>(comboBox);
            if (popup?.Child is FrameworkElement child)
            {
                TrackTree(child);
                HookRoot(child);
            }
        };
    }

    /// <summary>在可视化树中查找指定类型的后代元素。</summary>
    /// <typeparam name="T">目标类型。</typeparam>
    /// <param name="root">根元素。</param>
    /// <returns>第一个匹配的后代；未找到返回 null。</returns>
    private static T? FindVisualDescendant<T>(DependencyObject root)
        where T : DependencyObject
    {
        var childCount = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < childCount; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T match)
            {
                return match;
            }

            var nested = FindVisualDescendant<T>(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    /// <summary>为独立可视化根挂接布局变化扫描。</summary>
    /// <param name="root">根元素。</param>
    private static void HookRoot(FrameworkElement root)
    {
        var state = RootScans.GetOrCreateValue(root);
        if (state.Hooked)
        {
            return;
        }

        state.Hooked = true;
        root.LayoutUpdated += (_, _) => ScheduleRootScan(root);
    }

    /// <summary>调度一次独立可视化根扫描。</summary>
    /// <param name="root">根元素。</param>
    private static void ScheduleRootScan(FrameworkElement root)
    {
        var state = RootScans.GetOrCreateValue(root);
        if (state.Pending)
        {
            return;
        }

        state.Pending = true;
        root.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() =>
        {
            state.Pending = false;
            TrackTree(root);
        }));
    }

    /// <summary>注册单个对象属性的翻译状态与值变化监听。</summary>
    /// <param name="target">目标对象。</param>
    /// <param name="property">依赖属性。</param>
    /// <param name="ownerType">属性所属类型。</param>
    /// <param name="initialValue">初始文本。</param>
    private static void Track(
        DependencyObject target,
        DependencyProperty property,
        Type ownerType,
        string? initialValue,
        bool useMessageMode = false)
    {
        var states = StateTable.GetOrCreateValue(target);
        if (states.ContainsKey(property))
        {
            return;
        }

        var descriptor = DependencyPropertyDescriptor.FromProperty(property, ownerType);
        if (descriptor is null)
        {
            return;
        }

        var state = new PropertyState(target, property, descriptor, initialValue, useMessageMode);
        states[property] = state;
        _states.Add(new WeakReference<PropertyState>(state));

        EventHandler handler = (_, _) => OnTrackedValueChanged(state);
        state.Handler = handler;
        descriptor.AddValueChanged(target, handler);

        if (_service is not null && !_service.IsEnglish && !string.IsNullOrEmpty(initialValue))
        {
            ApplyTranslatedValue(state);
        }
    }

    /// <summary>被追踪属性的值变化回调：捕获最新英文源文本，中文界面下按需翻译。</summary>
    /// <param name="state">属性状态。</param>
    private static void OnTrackedValueChanged(PropertyState state)
    {
        if (state.IsApplying || !state.Target.TryGetTarget(out var target))
        {
            return;
        }

        var current = state.Descriptor.GetValue(target) as string;
        state.OriginalValue = current;
        state.LastAppliedValue = null;

        if (_service is null || _service.IsEnglish || string.IsNullOrEmpty(current))
        {
            return;
        }

        ApplyTranslatedValue(state);
    }

    /// <summary>把中文翻译应用到指定属性状态。</summary>
    /// <param name="state">属性状态。</param>
    private static void ApplyTranslatedValue(PropertyState state)
    {
        if (_service is null || !state.Target.TryGetTarget(out var target))
        {
            return;
        }

        var source = state.OriginalValue;
        if (string.IsNullOrEmpty(source))
        {
            return;
        }

        var translated = state.UseMessageMode
            ? _service.TranslateMessage(source)
            : _service.Translate(source);
        if (string.Equals(translated, source, StringComparison.Ordinal))
        {
            return;
        }

        state.LastAppliedValue = translated;
        state.IsApplying = true;
        try
        {
            target.SetCurrentValue(state.Property, translated);
        }
        finally
        {
            state.IsApplying = false;
        }
    }

    /// <summary>语言切换回调：刷新全部已追踪控件。</summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">事件参数。</param>
    private static void OnLanguageChanged(object? sender, EventArgs e)
    {
        var application = Application.Current;
        if (application is null)
        {
            ApplyLanguageToAllStates();
            return;
        }

        application.Dispatcher.Invoke(() =>
        {
            foreach (Window window in application.Windows)
            {
                TrackTree(window);
            }

            ApplyLanguageToAllStates();
        });
    }

    /// <summary>按当前语言重新应用所有已追踪属性。</summary>
    private static void ApplyLanguageToAllStates()
    {
        if (_service is null)
        {
            return;
        }

        for (var index = _states.Count - 1; index >= 0; index--)
        {
            if (!_states[index].TryGetTarget(out var state))
            {
                _states.RemoveAt(index);
                continue;
            }

            if (!state.Target.TryGetTarget(out var target))
            {
                continue;
            }

            if (!_service.IsEnglish)
            {
                if (state.OriginalValue is null)
                {
                    state.OriginalValue = state.Descriptor.GetValue(target) as string;
                }

                ApplyTranslatedValue(state);
            }
            else if (state.OriginalValue is not null)
            {
                var current = state.Descriptor.GetValue(target) as string;
                if (string.Equals(current, state.OriginalValue, StringComparison.Ordinal))
                {
                    state.LastAppliedValue = null;
                    continue;
                }

                state.IsApplying = true;
                try
                {
                    target.SetCurrentValue(state.Property, state.OriginalValue);
                    state.LastAppliedValue = null;
                }
                finally
                {
                    state.IsApplying = false;
                }
            }
        }
    }

    /// <summary>窗口扫描状态。</summary>
    private sealed class WindowScanState
    {
        /// <summary>是否已挂接布局事件。</summary>
        public bool Hooked { get; set; }

        /// <summary>是否已排队扫描。</summary>
        public bool Pending { get; set; }
    }

    /// <summary>单个对象属性的本地化状态。</summary>
    private sealed class PropertyState
    {
        /// <summary>创建属性状态。</summary>
        /// <param name="target">目标对象。</param>
        /// <param name="property">依赖属性。</param>
        /// <param name="descriptor">属性描述器。</param>
        /// <param name="initialValue">初始文本。</param>
        public PropertyState(
            DependencyObject target,
            DependencyProperty property,
            DependencyPropertyDescriptor descriptor,
            string? initialValue,
            bool useMessageMode = false)
        {
            Target = new WeakReference<DependencyObject>(target);
            Property = property;
            Descriptor = descriptor;
            OriginalValue = initialValue;
            UseMessageMode = useMessageMode;
        }

        /// <summary>目标对象弱引用。</summary>
        public WeakReference<DependencyObject> Target { get; }

        /// <summary>依赖属性。</summary>
        public DependencyProperty Property { get; }

        /// <summary>属性描述器。</summary>
        public DependencyPropertyDescriptor Descriptor { get; }

        /// <summary>是否按结构化消息模板模式翻译（参数保真，不走词汇表兜底）。</summary>
        public bool UseMessageMode { get; }

        /// <summary>最近一次的英文源文本。</summary>
        public string? OriginalValue { get; set; }

        /// <summary>最近一次写入的中文翻译。</summary>
        public string? LastAppliedValue { get; set; }

        /// <summary>是否正在应用翻译，防止回调重入。</summary>
        public bool IsApplying { get; set; }

        /// <summary>保持值变化事件处理器引用。</summary>
        public EventHandler? Handler { get; set; }
    }
}
