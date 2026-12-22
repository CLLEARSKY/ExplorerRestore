using ExplorerRestore.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Shapes;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Foundation;
using Windows.Foundation.Collections;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace ExplorerRestore
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    public partial class App : Application
    {
        private Window? _window;
        private SingleInstanceGuard? _instanceGuard;

        /// <summary>
        /// Initializes the singleton application object.  This is the first line of authored code
        /// executed, and as such is the logical equivalent of main() or WinMain().
        /// </summary>
        public App()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Invoked when the application is launched.
        /// </summary>
        /// <param name="args">Details about the launch request and process.</param>
        protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
        {
            _instanceGuard = SingleInstanceGuard.Acquire();
            if (!_instanceGuard.IsFirstInstance)
            {
                _instanceGuard.SignalActivate();
                ReleaseSingleInstance();
                Exit();
                return;
            }

            AppDomain.CurrentDomain.ProcessExit += (_, _) => ReleaseSingleInstance();

            var window = new MainWindow();
            _window = window;
            _instanceGuard.StartListening(() => window.DispatcherQueue.TryEnqueue(window.ShowMainWindow));
            window.Activate();
        }

        internal void ReleaseSingleInstance()
        {
            _instanceGuard?.Dispose();
            _instanceGuard = null;
        }
    }
}
