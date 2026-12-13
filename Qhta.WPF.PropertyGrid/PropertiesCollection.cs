using System.Collections.ObjectModel;
using System.ComponentModel;

namespace Qhta.WPF.PropertyGrid
{
  public class PropertiesCollection : ObservableCollection<IPropertyViewModel>
  {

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
