using System.Windows;

namespace Qhta.WPF.PropertyGrid.TestApp;

public partial class MainWindow : Window
{
    internal SampleViewModel Model { get; } = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = Model;
    }

    private void Reset_Click(object sender, RoutedEventArgs e) => Model.Reset();
    private void Add_Click(object sender, RoutedEventArgs e) => Model.Add();
    private void Remove_Click(object sender, RoutedEventArgs e) => Model.Remove(GridUnderTest.SelectedItem as SampleProperty);
    private void Change_Click(object sender, RoutedEventArgs e) => Model.ChangeValues();
    private void Sortable_Click(object sender, RoutedEventArgs e) => Model.IsSortable = !Model.IsSortable;
    private void Defaults_Click(object sender, RoutedEventArgs e) => GridUnderTest.EnableDefaultValue = !GridUnderTest.EnableDefaultValue;
    private void Loading_Click(object sender, RoutedEventArgs e) => Model.ToggleLoading();
    private void ClearLog_Click(object sender, RoutedEventArgs e) => Model.Log.Clear();
}
