using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Qhta.WPF.PropertyGrid
{

  /// <summary>A list of check boxes editing a value of an enum type marked with <see cref="FlagsAttribute"/>.</summary>
  /// <remarks>Checking the item with value zero clears all other items. Clearing the last checked item selects the zero item.</remarks>
  public class FlagsEnumEditor : ListBox
  {
    /// <summary>Identifies the <see cref="Value"/> property.</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(object),
      typeof(FlagsEnumEditor), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
        (d, _) => ((FlagsEnumEditor)d).RefreshItems()));

    /// <summary>Identifies the <see cref="EnumType"/> property.</summary>
    public static readonly DependencyProperty EnumTypeProperty = DependencyProperty.Register(nameof(EnumType), typeof(Type),
      typeof(FlagsEnumEditor), new PropertyMetadata(null, (d, _) => ((FlagsEnumEditor)d).CreateItems()));

    static FlagsEnumEditor()
    {
      DefaultStyleKeyProperty.OverrideMetadata(typeof(FlagsEnumEditor), new FrameworkPropertyMetadata(typeof(ListBox)));
    }

    /// <summary>Gets or sets the edited enum value. Null is shown as no flags set.</summary>
    public object? Value
    {
      get => GetValue(ValueProperty);
      set => SetValue(ValueProperty, value);
    }

    /// <summary>Gets or sets the enum type whose members are listed.</summary>
    public Type? EnumType
    {
      get => (Type?)GetValue(EnumTypeProperty);
      set => SetValue(EnumTypeProperty, value);
    }

    private List<FlagItem> flagItems = new();
    private bool refreshing;

    private void CreateItems()
    {
      flagItems = new List<FlagItem>();
      var type = EnumType;
      if (type != null && type.IsEnum)
      {
        foreach (var name in Enum.GetNames(type))
          flagItems.Add(new FlagItem(this, name, ToInt64(Enum.Parse(type, name))));
      }
      ItemsSource = flagItems;
      RefreshItems();
    }

    private void RefreshItems()
    {
      var current = Value is Enum enumValue ? ToInt64(enumValue) : 0;
      refreshing = true;
      try
      {
        foreach (var item in flagItems)
          item.SetChecked(item.Flag == 0 ? current == 0 : (current & item.Flag) == item.Flag);
      }
      finally
      {
        refreshing = false;
      }
    }

    private void ItemChanged(FlagItem item, bool isChecked)
    {
      if (refreshing || EnumType is not { IsEnum: true } type)
        return;
      var current = Value is Enum enumValue ? ToInt64(enumValue) : 0;
      var result = item.Flag == 0
        ? 0 // checking the zero item clears all other items
        : isChecked ? current | item.Flag : current & ~item.Flag;
      if (item.Flag == 0 && !isChecked)
        result = current; // the zero item cannot be unchecked directly
      if (result == current && Value is Enum)
      {
        RefreshItems();
        return;
      }
      SetCurrentValue(ValueProperty, Enum.ToObject(type, result));
    }

    private static long ToInt64(object value) =>
      Enum.GetUnderlyingType(value.GetType()) == typeof(ulong)
        ? unchecked((long)Convert.ToUInt64(value))
        : Convert.ToInt64(value);

    /// <summary>A check box item representing one member of the enum type.</summary>
    public sealed class FlagItem : INotifyPropertyChanged
    {
      private readonly FlagsEnumEditor owner;
      private bool isChecked;

      internal FlagItem(FlagsEnumEditor owner, string name, long flag)
      {
        this.owner = owner;
        Name = name;
        Flag = flag;
      }

      /// <summary>Gets the member name.</summary>
      public string Name { get; }

      /// <summary>Gets the member value.</summary>
      public long Flag { get; }

      /// <summary>Gets or sets whether the member is included in the edited value.</summary>
      public bool IsChecked
      {
        get => isChecked;
        set
        {
          if (isChecked == value)
            return;
          isChecked = value;
          PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChecked)));
          owner.ItemChanged(this, value);
          // The editor may have rejected the change, so the check box must show the actual state.
          owner.RefreshItems();
        }
      }

      internal void SetChecked(bool value)
      {
        if (isChecked == value)
          return;
        isChecked = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChecked)));
      }

      /// <inheritdoc />
      public event PropertyChangedEventHandler? PropertyChanged;
    }
  }
}
