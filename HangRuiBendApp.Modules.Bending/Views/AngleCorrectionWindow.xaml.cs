using System.Windows;

namespace HangRuiBendApp.Modules.Bending.Views;

public partial class AngleCorrectionWindow : Window
{
    public AngleCorrectionWindow()
    {
        InitializeComponent();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
