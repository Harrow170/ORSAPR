namespace Jar.Plugin
{
    using System.ComponentModel;
    using System.Windows;
    using Jar.ViewModel;
    using Jar.Wrapper;

    /// <summary>Главное окно плагина построения банки.</summary>
    public partial class MainWindow : Window
    {
        /// <summary>Модель представления, связанная с полями окна.</summary>
        private readonly MainViewModel _model =
            new MainViewModel(new JarBuilder());

        /// <summary>
        /// Загружает разметку и подключает обработчик ошибок.
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
            DataContext = _model;
            _model.BuildFailed += message =>
                MessageBox.Show(
                    this,
                    message,
                    "Ошибка построения",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
        }

        /// <summary>Запрещает закрытие окна во время построения.</summary>
        /// <param name="e">
        /// Аргументы события с признаком отмены закрытия.
        /// </param>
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
