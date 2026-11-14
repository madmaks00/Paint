using System.Windows.Media.Animation;
using System.Windows;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Markup;
using System.Collections.Generic;

namespace WpfApp4
{
    public partial class MainWindow
    {
        protected override async void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (_isClosing)
            {
                base.OnClosing(e);
                return;
            }
            e.Cancel = true;
            if (_closeRequested) return;
            _closeRequested = true;
            bool saved = await RunDocumentOperationAsync(async () =>
            {
                SelectElements(null);
                SelectElement(null);
                await SaveActiveProjectAsync(false, true);
            });
            if (!saved)
            {
                _closeRequested = false;
                return;
            }
            HistoryUndoChanged -= OnUndoStateChanged;
            HistoryRedoChanged -= OnRedoStateChanged;
            var fadeOut = new DoubleAnimation(Opacity, 0, TimeSpan.FromSeconds(0.1));
            fadeOut.Completed += (_, _) => { _isClosing = true; Close(); };
            BeginAnimation(OpacityProperty, fadeOut);
        }
        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Создаём анимацию прозрачности
            var fadeIn = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = new Duration(TimeSpan.FromSeconds(0.4)),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } // плавное замедление
            };

            // Запускаем анимацию
            this.BeginAnimation(Window.OpacityProperty, fadeIn);
        }
        private void ToggleFull_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState = WindowState.Normal : WindowState = WindowState.Maximized;
        }
        private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = System.Windows.WindowState.Minimized;
        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                if (WindowState == WindowState.Maximized)
                {
                    // Выходим из фуллскрина
                    WindowState = WindowState.Normal;
                    ResizeMode = ResizeMode.CanResize;

                    // Корректируем позицию окна под курсором, чтобы не прыгало
                    var mouseX = e.GetPosition(this).X;
                    var screenWidth = SystemParameters.WorkArea.Width;
                    var windowWidth = this.Width;

                    // Рассчитываем новую позицию окна так, чтобы курсор оставался на "шапке"
                    Left = (screenWidth - windowWidth) * (mouseX / screenWidth);
                    Top = 0;
                }
                DragMove();
            }
        }
        private void Window_StateChanged(object sender, EventArgs e)
        {
            GeneralGrid.Margin = this.WindowState == WindowState.Maximized ? GeneralGrid.Margin = new Thickness(6) : GeneralGrid.Margin = new Thickness(0);
        }
    }
}
