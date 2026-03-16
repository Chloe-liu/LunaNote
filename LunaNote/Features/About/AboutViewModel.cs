using Prism.Commands;
using Prism.Mvvm;
using System.Diagnostics;

namespace LunaNote.ViewModels
{
    public class AboutViewModel : BindableBase
    {
        private DelegateCommand? _visitGitHubCommand;

        public DelegateCommand VisitGitHubCommand =>
            _visitGitHubCommand ??= new DelegateCommand(ExecuteVisitGitHubCommand);

        private void ExecuteVisitGitHubCommand()
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "https://github.com/PrismLibrary/Prism",
                UseShellExecute = true
            });
        }
    }
}