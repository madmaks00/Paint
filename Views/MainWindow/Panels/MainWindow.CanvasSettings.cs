using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace WpfApp4
{
    public partial class MainWindow
    {
        private void ManageCanvas_Click(object sender, RoutedEventArgs e)
        {
            if (_documentBusy) return;
            if (_sidebarShown)
            {
                // --- ЛОГИКА: Скрываем сайдбар, ВКЛЮЧАЕМ инструменты ---
                ToggleBrush_Click(sender, e);
                toggleClearButton.IsChecked = true;
                Settings.IsChecked = false;
                ToggleSidebar(false);

                // Включаем элементы и плавно возвращаем прозрачность к 1.0
                
            }
            else
            {
                // --- ЛОГИКА: Показываем сайдбар, ОТКЛЮЧАЕМ инструменты ---
                ToggleDrawing_Click(sender, e);
                ToggleDrawBtn.IsChecked = true;
                Settings.IsChecked = true;
                ToggleSidebar(true);

                // Отключаем элементы и плавно снижаем прозрачность до 0.35
                
            }
        }
        private void ChangeSizeinkCanvas_Click(object sender, RoutedEventArgs e)
        {
            ChangeSizeinkCanvasPopup.IsOpen = true;
        }
        private async void ApplySizeinkCanvasButton_Click(object sender, RoutedEventArgs e)
        {
            await RunDocumentOperationAsync(async () =>
            {
                // ... (Ваш код парсинга размеров) ...
                double currentWidth = inkCanvas.ActualWidth;
                double currentHeight = inkCanvas.ActualHeight;

                if (!double.TryParse(WidthInputinkCanvas.Text, out double newWidth) || newWidth <= 0) newWidth = currentWidth;
                if (!double.TryParse(HeightInputinkCanvas.Text, out double newHeight) || newHeight <= 0) newHeight = currentHeight;

                // 1. Применяем размер холста
                inkCanvas.Width = newWidth;
                inkCanvas.Height = newHeight;

                // 2. Обновляем карточку
                if (!string.IsNullOrEmpty(currentField))
                {
                    var item = Projects.FirstOrDefault(p =>
                        System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, p.StrokesFileName)
                        .Equals(currentField, StringComparison.OrdinalIgnoreCase));

                    if (item != null)
                    {
                        // Просто меняем свойство
                        item.Dimensions = $"{newWidth} x {newHeight}";

                        // ВАЖНО: Принудительно обновляем отображение списка
                        CanvasListBox.Items.Refresh();

                        // Сохраняем метаданные в JSON, чтобы при перезапуске тоже сохранилось
                        await SaveProjectsMetadataAsync();
                    }
                }

                ChangeSizeinkCanvasPopup.IsOpen = false;
            });
        }

        private void CancelChangeSizeinkCanvasButton_Click(object sender, RoutedEventArgs e)
        {
            ChangeSizeinkCanvasPopup.IsOpen = false;
        }
    }
}
