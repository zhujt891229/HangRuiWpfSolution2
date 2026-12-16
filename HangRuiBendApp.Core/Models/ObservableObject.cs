using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 可观察对象基类，为模型与 ViewModel 提供属性变更通知能力（INotifyPropertyChanged）。
/// </summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    /// <summary>属性值发生变化时触发的事件，供 WPF 绑定系统刷新界面。</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// 赋值给字段并在值确实发生变化时触发 <see cref="PropertyChanged"/> 通知。
    /// </summary>
    /// <typeparam name="T">字段的类型。</typeparam>
    /// <param name="field">要赋值的 backing field。</param>
    /// <param name="value">待写入的新值。</param>
    /// <param name="propertyName">属性名，默认取调用方成员名。</param>
    /// <returns>值发生变化返回 true，否则返回 false。</returns>
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }

    /// <summary>
    /// 主动触发指定属性的变更通知，用于集合内容变化等无法由字段赋值触发的场景。
    /// </summary>
    /// <param name="propertyName">需要通知的属性名，默认取调用方成员名。</param>
    protected void RaisePropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
