using System.Windows;
using System.Windows.Controls;
using AppCore;
using AppUI.Classes;
using AppUI.ViewModels;

namespace AppUI.UserControls
{
    /// <summary>
    /// Interaction logic for PackIroUserControl.xaml
    /// </summary>
    public partial class PatchIroUserControl : UserControl
    {
        PatchIroViewModel ViewModel { get; set; }

        public PatchIroUserControl()
        {
            InitializeComponent();

            ViewModel = new PatchIroViewModel(isAdvancedPatching: false);
            this.DataContext = ViewModel;
        }

        private void btnGo_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel.Validate())
            {
                ViewModel.PatchIro();
            }
        }

        private void btnBrowseNewIro_Click(object sender, RoutedEventArgs e)
        {
            string saveFile = FileDialogHelper.BrowseForFile(
                "*.iroj|*.iroj",
                ResourceHelper.Get(StringKey.SelectIroFile)
            );

            if (!string.IsNullOrEmpty(saveFile))
            {
                ViewModel.PathToNewIroFile = saveFile;
            }
        }

        private void btnBrowseOriginalIro_Click(object sender, RoutedEventArgs e)
        {
            string sourceFolder = FileDialogHelper.BrowseForFile(
                "*.iroj|*.iroj",
                ResourceHelper.Get(StringKey.SelectIroFile)
            );

            if (!string.IsNullOrEmpty(sourceFolder))
            {
                ViewModel.PathToOriginalIroFile = sourceFolder;
            }
        }

        private void btnBrowseIrop_Click(object sender, RoutedEventArgs e)
        {
            string saveFile = FileDialogHelper.OpenSaveDialog(
                $"{ResourceHelper.Get(StringKey.IroPatchFiles)}|*.irojp",
                ResourceHelper.Get(StringKey.SaveAsIropTitle)
            );

            if (!string.IsNullOrEmpty(saveFile))
            {
                ViewModel.PathToIropFile = saveFile;
            }
        }
    }
}
