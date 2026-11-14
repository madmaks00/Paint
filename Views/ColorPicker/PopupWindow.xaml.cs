using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Media;
namespace WpfApp4
{
    public partial class PopupWindow : Window
    {
        private InkCanvas _inkCanvas;
        public event Action<Color> ColorChanged;
        public bool IsInkMode { get; set; } = true;
        public PopupWindow(InkCanvas inkCanvas, Button btnClr)
        {
            InitializeComponent();
            this.Opacity = 0;
            this.Loaded += PopupWindow_Loaded;

            _inkCanvas = inkCanvas;

            // Логика выбора цвета
            colorCanvas.SelectedColorChanged += (s, e) =>
            {
                if (e.NewValue.HasValue)
                {
                    Color newColor = e.NewValue.Value;

                    // А. Если включен режим кисти — меняем настройки канваса
                    if (IsInkMode && _inkCanvas != null)
                    {
                        _inkCanvas.DefaultDrawingAttributes.Color = newColor;

                    }
                    if (btnClr != null)
                    {
                        btnClr.Background = new SolidColorBrush(newColor);
                    }
                    // Б. Всегда вызываем событие, чтобы подписчики (Заливка/Контур) узнали о цвете
                    ColorChanged?.Invoke(newColor);
                }
            };
        }
        private void PopupWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Создаём анимацию прозрачности
            var fadeIn = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = new Duration(TimeSpan.FromSeconds(0.2)),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } // плавное замедление
            };

            // Запускаем анимацию
            this.BeginAnimation(Window.OpacityProperty, fadeIn);
        }
        private bool _isClosing = false;
        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (!_isClosing)
            {
                e.Cancel = true; // отменяем обычное закрытие первый раз
                _isClosing = true; // ставим флаг, что закрытие уже идёт

                var fadeOut = new DoubleAnimation
                {
                    From = this.Opacity,
                    To = 0,
                    Duration = TimeSpan.FromSeconds(0.2)
                };

                fadeOut.Completed += (s, _) => this.Close(); // после анимации вызвать повторно Close

                this.BeginAnimation(Window.OpacityProperty, fadeOut);
            }
            else
            {
                base.OnClosing(e); // теперь закрываем реально
            }
        }
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {

            this.Owner.Focus();

        }
        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }
    }
}
