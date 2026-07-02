using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace SysAdminX.Core;

/// <summary>
/// Resolves a View for a ViewModel by naming convention:
///   Namespace  ...ViewModels...  ->  ...Views...
///   Type name  FooViewModel      ->  FooView
/// This lets every module auto-wire its View without registering a DataTemplate
/// per module. Falls back to null (so any explicit DataTemplate still applies).
/// </summary>
public sealed class ModuleViewLocator : DataTemplateSelector
{
    private static readonly Dictionary<Type, DataTemplate?> Cache = new();

    public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
    {
        if (item is null)
            return null;

        var vmType = item.GetType();
        if (Cache.TryGetValue(vmType, out var cached))
            return cached;

        DataTemplate? template = null;
        var fullName = vmType.FullName;
        if (!string.IsNullOrEmpty(fullName) && fullName.Contains("ViewModel"))
        {
            // "A.ViewModels.FooViewModel" -> "A.Views.FooView"
            var viewTypeName = fullName.Replace("ViewModel", "View");
            var viewType = vmType.Assembly.GetType(viewTypeName);
            if (viewType is not null && typeof(FrameworkElement).IsAssignableFrom(viewType))
            {
                var factory = new FrameworkElementFactory(viewType);
                template = new DataTemplate(vmType) { VisualTree = factory };
                template.Seal();
            }
        }

        Cache[vmType] = template;
        return template;
    }
}
