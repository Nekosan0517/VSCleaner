using System.Windows;
using VSCleaner.ViewModels;

namespace VSCleaner
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void ListBox_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var folders = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (DataContext is MainViewModel vm && folders != null)
                {
                    foreach (var folder in folders) vm.AddPath(folder);
                }
            }
        }
    }
}