using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Qhta.WPF.PropertyGrid
{

  /// <summary>Selects a property value template from the host's resources.</summary>
  /// <param name="host">The element used to look up templates.</param>
  public class PropertyTemplateSelector(FrameworkElement host): DataTemplateSelector
  {
    /// <summary>Gets or sets whether the full editor is selected for properties with the <see cref="PropertyAction.Edit"/> action.</summary>
    /// <remarks>When false, such properties use a shortened summary template. The editor window sets it to true.</remarks>
    public bool UseEditor { get; init; }

    private DataTemplate? FindTypeTemplate(Type type, string kind)
    {
      for (Type? current = type; current != null && current != typeof(object); current = current.BaseType)
      {
        var template = (DataTemplate?)host.TryFindResource($"DataTemplate.Property.{current.Name}{kind}Template");
        if (template != null)
          return template;
      }
      return null;
    }

    private static readonly Dictionary<string, DataTemplate?> NamedViewTemplates = new();

    /// <summary>Looks for a view dedicated to the property: a template resource or a control type named <c>{Name}View</c>.</summary>
    private DataTemplate? FindNamedViewTemplate(string propertyName)
    {
      var viewName = propertyName + "View";
      var resource = (DataTemplate?)host.TryFindResource($"DataTemplate.Property.{viewName}Template");
      if (resource != null)
        return resource;
      lock (NamedViewTemplates)
      {
        if (NamedViewTemplates.TryGetValue(viewName, out var cached))
          return cached;
        var viewType = FindViewType(viewName);
        DataTemplate? template = null;
        if (viewType != null)
        {
          var valueProperty = DependencyPropertyDescriptor.FromName("Value", viewType, viewType)?.DependencyProperty;
          var readOnlyProperty = DependencyPropertyDescriptor.FromName("IsReadOnly", viewType, viewType)?.DependencyProperty;
          if (valueProperty != null)
          {
            var factory = new FrameworkElementFactory(viewType);
            factory.SetBinding(valueProperty, new Binding("Value") { Mode = BindingMode.TwoWay, ValidatesOnExceptions = true });
            if (readOnlyProperty != null)
              factory.SetBinding(readOnlyProperty, new Binding("Readonly"));
            template = new DataTemplate { VisualTree = factory };
            template.Seal();
          }
        }
        NamedViewTemplates[viewName] = template;
        return template;
      }
    }

    private static Type? FindViewType(string viewName)
    {
      foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
      {
        if (assembly.IsDynamic)
          continue;
        var name = assembly.GetName().Name;
        if (name != null && (name.StartsWith("System", StringComparison.Ordinal) || name.StartsWith("Microsoft", StringComparison.Ordinal) ||
                             name.StartsWith("Presentation", StringComparison.Ordinal) || name == "WindowsBase" || name == "mscorlib"))
          continue;
        Type[] types;
        try
        {
          types = assembly.GetExportedTypes();
        }
        catch (Exception)
        {
          continue;
        }
        foreach (var type in types)
          if (type.Name == viewName && !type.IsAbstract && typeof(FrameworkElement).IsAssignableFrom(type) &&
              type.GetConstructor(Type.EmptyTypes) != null)
            return type;
      }
      return null;
    }

    /// <inheritdoc />
    public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
    {
      if (item != null)
      {
        var propertyInfo = item as IPropertyViewModel;
        if (propertyInfo == null)
          return base.SelectTemplate(item, container);

        if (propertyInfo.IsComposite)
          return (DataTemplate?)host.TryFindResource("DataTemplate.Property.CompositeValueTemplate")
            ?? base.SelectTemplate(item, container);

        DataTemplate? template = null;
        if (propertyInfo.Action == PropertyAction.Edit)
        {
          if (UseEditor)
          {
            template = FindNamedViewTemplate(propertyInfo.Name);
            if (template != null)
              return template;
          }
          template = FindTypeTemplate(propertyInfo.ValueType, UseEditor ? "Value" : "Summary");
          if (template != null)
            return template;
          if (!UseEditor)
          {
            template = (DataTemplate?)host.TryFindResource("DataTemplate.Property.ReadonlyValueTemplate");
            if (template != null)
              return template;
          }
        }
        if (propertyInfo.IsLongText && propertyInfo.ValueType == typeof(string))
        {
          template = (DataTemplate?)host.TryFindResource(propertyInfo.Readonly
            ? "DataTemplate.Property.LongTextReadonlyValueTemplate"
            : "DataTemplate.Property.LongTextValueTemplate");
          if (template != null)
            return template;
        }
        if (propertyInfo.Readonly)
          template = (DataTemplate)host.TryFindResource("DataTemplate.Property.ReadonlyValueTemplate");
        if (template != null)
          return template;
        if (!propertyInfo.IsEnum && propertyInfo.ValueType.IsEnum && propertyInfo.ValueType.IsDefined(typeof(FlagsAttribute), false))
        {
          template = (DataTemplate?)host.TryFindResource("DataTemplate.Property.FlagsEnumValueTemplate");
          if (template != null)
            return template;
        }
        var valueType = Nullable.GetUnderlyingType(propertyInfo.ValueType) ?? propertyInfo.ValueType;
        var typeName = propertyInfo.IsEnum ? (propertyInfo.IsEditableSelection || propertyInfo.SelectionDisplayNames != null ? "Selection" : "Enum") : valueType == typeof(DateTime) ? "Datetime" :
          valueType == typeof(uint) ? "Uint32" : valueType == typeof(ushort) ? "Uint16" :
          valueType.Name;
        template = (DataTemplate)host.TryFindResource($"DataTemplate.Property.{typeName}ValueTemplate");
        if (template != null)
          return template;
        if (!propertyInfo.IsEnum)
        {
          // A type without its own template uses the template of its nearest base type.
          for (var baseType = propertyInfo.ValueType.BaseType; baseType != null && baseType != typeof(object); baseType = baseType.BaseType)
          {
            template = (DataTemplate?)host.TryFindResource($"DataTemplate.Property.{baseType.Name}ValueTemplate");
            if (template != null)
              return template;
          }
        }
        template = (DataTemplate)host.TryFindResource("DataTemplate.Property.ReadonlyValueTemplate");
        if (template != null)
          return template;
      }
      return base.SelectTemplate(item, container);
    }
  }
}
