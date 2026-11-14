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
            // Finish the original cancellable Closing event before issuing the final close.
            _ = Dispatcher.BeginInvoke(new Action(() => { _isClosing = true; Close(); }));
        }
        private void ToggleFull_Click(object sender, RoutedEventArgs e)
        {
            if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
            else SystemCommands.MaximizeWindow(this);
        }
        private void Minimize_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);
        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2 && e.ChangedButton == MouseButton.Left)
            {
                ToggleFull_Click(sender, e);
                e.Handled = true;
                return;
            }
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                if (WindowState == WindowState.Maximized)
                {
                    // Выходим из фуллскрина
                    WindowState = WindowState.Normal;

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
