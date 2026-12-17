using System;
using System.Windows;
using System.Windows.Controls;

namespace Qhta.WPF.PropertyGrid
{

  /// <summary>Selects a property value template from the host's resources.</summary>
  /// <param name="host">The element used to look up templates.</param>
  public class PropertyTemplateSelector(FrameworkElement host): DataTemplateSelector
  {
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
        var typeName = propertyInfo.IsEnum ? "Enum" : propertyInfo.ValueType == typeof(DateTime) ? "Datetime" :
          propertyInfo.ValueType == typeof(uint) ? "Uint32" : propertyInfo.ValueType == typeof(ushort) ? "Uint16" :
          propertyInfo.ValueType.Name;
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
