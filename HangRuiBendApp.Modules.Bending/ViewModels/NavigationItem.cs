using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

public sealed class NavigationItem : BindableBase
{
    private bool _isSelected;

    public NavigationItem(string title, string description, string viewName, string icon)
    {
        Title = title;
        Description = description;
        ViewName = viewName;
        Icon = icon;
    }

    public string Title { get; }

    public string Description { get; }

    public string ViewName { get; }

    public string Icon { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
