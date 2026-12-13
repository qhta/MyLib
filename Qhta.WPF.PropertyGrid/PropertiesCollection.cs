using System.Collections.ObjectModel;
using System.ComponentModel;

namespace Qhta.WPF.PropertyGrid
{
  /// <summary>An observable collection of property view models with a loading state.</summary>
  public class PropertiesCollection : ObservableCollection<IPropertyViewModel>
  {

    /// <summary>Gets or sets whether the collection is loading and notifies observers of changes.</summary>
    public virtual bool IsLoading
    {
      get => isLoading;
      set
      {
        if (isLoading != value)
        {
          isLoading = value;
          OnPropertyChanged(new PropertyChangedEventArgs(nameof(IsLoading)));
        }
      }
    }
    private bool isLoading;
  }
}
