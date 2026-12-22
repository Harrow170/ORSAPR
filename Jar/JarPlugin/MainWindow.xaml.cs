namespace Jar.Plugin
{
    using System.ComponentModel;
    using System.Windows;
    using Jar.ViewModel;
    using Jar.Wrapper;

    public partial class MainWindow : Window
    {
        private readonly MainViewModel _model = new(new JarBuilder());

        public MainWindow()
        {
            InitializeComponent();
            DataContext = _model;
            _model.BuildFailed += message => MessageBox.Show(this, message, "Ошибка построения",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            if (_model.IsBusy)
            {
                e.Cancel = true;
            }
        }
    }
}
