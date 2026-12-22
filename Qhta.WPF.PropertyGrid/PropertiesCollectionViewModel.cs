using System;
using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Data;

namespace Qhta.WPF.PropertyGrid;

/// <summary>Hosts a collection of property view models with filtering, sorting, and logging.</summary>
public class PropertiesCollectionViewModel: IPropertiesHostViewModel, INotifyPropertyChanged
{
  private bool isSortable;
  private string? categoryFilter;

  /// <inheritdoc />
  public virtual PropertiesCollection Properties { get; } = new();

  /// <summary>Filters by one category name; null or whitespace shows all properties.</summary>
  /// <remarks>Category names are comma-separated, trimmed, and matched case-insensitively.</remarks>
  public virtual string? CategoryFilter
  {
    get => categoryFilter;
    set
    {
      var filter = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
      if (categoryFilter != filter)
      {
        var view = CollectionViewSource.GetDefaultView(Properties);
        if (view is ICollectionViewLiveShaping liveView && liveView.CanChangeLiveFiltering)
        {
          if (!liveView.LiveFilteringProperties.Contains(nameof(IPropertyViewModel.Category)))
            liveView.LiveFilteringProperties.Add(nameof(IPropertyViewModel.Category));
          liveView.IsLiveFiltering = true;
        }
        categoryFilter = filter;
        view.Filter = filter == null ? null : item => item is IPropertyViewModel property &&
          property.Category?.Split(',').Any(category => string.Equals(category.Trim(), filter, StringComparison.OrdinalIgnoreCase)) == true;
        OnPropertyChanged();
      }
    }
  }

  /// <summary>Gets or sets whether the default collection view sorts by display name.</summary>
  /// <remarks>Disabling sorting restores the underlying collection order.</remarks>
  public virtual bool IsSortable
  {
    get => isSortable;
    set
    {
      if (isSortable != value)
      {
        isSortable = value;
        ApplySorting(Properties, value);
        OnPropertyChanged();
      }
    }
  }

  /// <summary>Gets the newest-first log of messages.</summary>
  public ObservableCollection<string> Log { get; } = new();


  /// <inheritdoc />
  public event PropertyChangedEventHandler? PropertyChanged;

  /// <summary>Clears the hosted property collection.</summary>
  public virtual void Reset()
  {
    Properties.Clear();
  }



  /// <summary>Adds a timestamped message to the log, retaining at most 300 entries.</summary>
  /// <param name="message">The message to add.</param>
  public virtual void WriteLog(string message)
  {
    Log.Insert(0, $"{DateTime.Now:HH:mm:ss}  {message}");
    if (Log.Count > 300)
      Log.RemoveAt(Log.Count - 1);
  }

  /// <summary>Raises the property-changed event.</summary>
  /// <param name="name">The property name; defaults to the calling member name.</param>
  public virtual void OnPropertyChanged([CallerMemberName] string? name = null) =>
      PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

  internal static void ApplySorting(IEnumerable properties, bool sortable) =>
    ApplyView(properties, sortable, CollectionViewSource.GetDefaultView(properties).GroupDescriptions.Count > 0);

  internal static void ApplyView(IEnumerable properties, bool sortable, bool groupByCategory)
  {
    var view = CollectionViewSource.GetDefaultView(properties);
    using (view.DeferRefresh())
    {
      view.GroupDescriptions.Clear();
      view.SortDescriptions.Clear();
      if (groupByCategory)
      {
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(IPropertyViewModel.Category), new CategoryGroupConverter()));
        view.SortDescriptions.Add(new SortDescription(nameof(IPropertyViewModel.Category), ListSortDirection.Ascending));
      }
      if (sortable)
        view.SortDescriptions.Add(new SortDescription(nameof(IPropertyViewModel.DisplayName), ListSortDirection.Ascending));
    }
  }

  /// <summary>Maps a property category to a group name; an empty category becomes the localized "other" name.</summary>
  private sealed class CategoryGroupConverter : IValueConverter
  {
    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
    {
      var category = (value as string)?.Trim();
      return string.IsNullOrEmpty(category) ? PropertyGridStrings.OtherCategory : category!;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
      throw new NotSupportedException();
  }

}