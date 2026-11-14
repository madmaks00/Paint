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
        private void OpenOverlay_Click(object sender, RoutedEventArgs e)
        {
            if (_editingItem == null)
            {
                ClearInputs(); // Очищаем поля
                EditOrCreateCanvas.Content = "Создать"; // Возвращаем текст
                TitlePopupCanvas.Text = "Новый проект";
            }
            else
            {
                EditOrCreateCanvas.Content = "Изменить";
                TitlePopupCanvas.Text = "Редактирование";
            }
            NewCanvasOverlay.Visibility = Visibility.Visible;

            // 1. Анимация ФОНА (Только прозрачность)
            DoubleAnimation dimFade = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.2));
            DimmerBorder.BeginAnimation(OpacityProperty, dimFade);

            // 2. Анимация ОКНА (Прозрачность + Сдвиг)
            DoubleAnimation popupFade = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.2));

            // Сдвиг от 30px снизу до 0
            DoubleAnimation popupSlide = new DoubleAnimation(30, 0, TimeSpan.FromSeconds(0.25));
            popupSlide.DecelerationRatio = 0.7; // Эффект торможения в конце

            PopupContainer.BeginAnimation(OpacityProperty, popupFade);
            PopupSlideTransform.BeginAnimation(TranslateTransform.YProperty, popupSlide);
            NewCanvasOverlay.Visibility = Visibility.Visible;
        }
        private void CloseOverlay_Click(object sender, RoutedEventArgs e)
        {
            // 1. Исчезновение ФОНА
            DoubleAnimation dimFade = new DoubleAnimation(1, 0, TimeSpan.FromSeconds(0.15));
            DimmerBorder.BeginAnimation(OpacityProperty, dimFade);

            // 2. Исчезновение ОКНА
            DoubleAnimation popupFade = new DoubleAnimation(1, 0, TimeSpan.FromSeconds(0.15));
            DoubleAnimation popupSlide = new DoubleAnimation(0, 20, TimeSpan.FromSeconds(0.15));

            // Когда анимация окна закончилась — скрываем всё
            popupFade.Completed += (s, _) =>
            {
                NewCanvasOverlay.Visibility = Visibility.Collapsed;
                AddCanvasBtn.IsChecked = false;
            };

            PopupContainer.BeginAnimation(OpacityProperty, popupFade);
            PopupSlideTransform.BeginAnimation(TranslateTransform.YProperty, popupSlide);
            NewCanvasOverlay.Visibility = Visibility.Collapsed;
            AddCanvasBtn.IsChecked = false;
            _editingItem = null;
        }
        private void SelectImage_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Images|*.png;*.jpg;*.jpeg";

            if (dlg.ShowDialog() == true)
            {
                // 1. ВАЖНО: Сохраняем полный путь в переменную
                tempImagePath = dlg.FileName;

                // 2. Обновляем текст в интерфейсе (только имя файла)
                P_FileName.Text = System.IO.Path.GetFileName(dlg.FileName);
            }
        }
        private void ClearInputs()
        {
            P_Name.Text = "";
            P_Width.Text = "1920";
            P_Height.Text = "1080";
            P_Desc.Text = "";
            P_FileName.Text = "Нет файла";
            tempImagePath = "";
        }
        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9]+");
            e.Handled = regex.IsMatch(e.Text);
        }
        private void EditItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is CanvasItem itemToEdit)
            {
                // Запоминаем, что мы редактируем этот элемент
                _editingItem = itemToEdit;

                // Заполняем поля данными из этого элемента
                P_Name.Text = itemToEdit.Name;
                P_Desc.Text = itemToEdit.Description;

                // Размеры (парсим строку "1920 x 1080")
                var dims = itemToEdit.Dimensions.Split(new[] { " x " }, StringSplitOptions.None);
                if (dims.Length == 2)
                {
                    P_Width.Text = dims[0];
                    P_Height.Text = dims[1];
                }

                // Картинка
                tempImagePath = itemToEdit.ImagePath;
                P_FileName.Text = string.IsNullOrEmpty(tempImagePath) ? "Нет файла" : System.IO.Path.GetFileName(tempImagePath);

                // Меняем заголовок окна и кнопки (для UX)
                // (Можно добавить TextBlock x:Name="PopupTitle" в XAML чтобы менять текст "Новый проект" на "Редактирование")

                // Открываем окно
                OpenOverlay_Click(null, null);
            }
        }
        private async void CreateCanvas_Click(object sender, RoutedEventArgs e)
        {
            await RunDocumentOperationAsync(async () =>
            {
                if (string.IsNullOrWhiteSpace(P_Name.Text)) return;

                // --- ЛОГИКА РЕДАКТИРОВАНИЯ ---
                if (_editingItem != null)
                {
                    var updatedItem = new CanvasItem
                    {
                        Name = P_Name.Text,
                        Dimensions = $"{P_Width.Text} x {P_Height.Text}",
                        Description = P_Desc.Text,
                        ImagePath = !string.IsNullOrEmpty(tempImagePath) ? tempImagePath : _editingItem.ImagePath, // Сохраняем старую картинку, если новую не выбрали
                        StrokesFileName = _editingItem.StrokesFileName,
                        ObjectsFileName = _editingItem.ObjectsFileName
                    };

                    // 1. Обновляем данные в списке (UI)
                    int index = Projects.IndexOf(_editingItem);
                    if (index != -1)
                    {
                        Projects[index] = updatedItem;
                    }

                    // =========================================================
                    // 2. ПРОВЕРКА: ОТКРЫТ ЛИ ЭТОТ ПРОЕКТ ПРЯМО СЕЙЧАС?
                    // =========================================================

                    // Формируем полный путь к файлу штрихов редактируемого элемента
                    string editingPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, _editingItem.StrokesFileName);

                    // Сравниваем с currentField (глобальная переменная пути открытого файла)
                    // Используем OrdinalIgnoreCase для надежности
                    if (string.Equals(currentField, editingPath, StringComparison.OrdinalIgnoreCase))
                    {
                        // ДА, ЭТОТ ПРОЕКТ ОТКРЫТ. МЕНЯЕМ ПАРАМЕТРЫ inkCanvas СРАЗУ ЖЕ.

                        // 1. Применяем новые размеры
                        if (double.TryParse(P_Width.Text, out double w) && double.TryParse(P_Height.Text, out double h))
                        {
                            inkCanvas.Width = w;
                            inkCanvas.Height = h;
                        }

                        // (Опционально) Если вы хотите менять фон при смене картинки в режиме редактирования:
                        /*
                        if (!string.IsNullOrEmpty(tempImagePath))
                        {
                            // Логика установки фона из tempImagePath
                        }
                        */

                        // Сразу сохраняем изменения размеров в файл объектов, чтобы не потерять их при краше
                        if (!string.IsNullOrEmpty(currentObjectsFile))
                        {
                            await SaveActiveProjectAsync(false, false);
                        }
                    }
                    // =========================================================

                    _editingItem = null;
                }
                // --- ЛОГИКА СОЗДАНИЯ НОВОГО ---
                else
                {
                    await SaveActiveProjectAsync(false, false);
                    string uniqueId = Guid.NewGuid().ToString();

                    var newItem = new CanvasItem
                    {
                        Name = P_Name.Text,
                        Dimensions = $"{P_Width.Text} x {P_Height.Text}",
                        Description = P_Desc.Text,
                        ImagePath = tempImagePath,
                        StrokesFileName = $"strokes_{uniqueId}.bin",
                        ObjectsFileName = $"objects_{uniqueId}.json"
                    };

                    Projects.Insert(0, newItem);
                    CanvasListBox.SelectedItem = newItem;

                    if (double.TryParse(P_Width.Text, out double w) && double.TryParse(P_Height.Text, out double h))
                    {
                        inkCanvas.Width = w;
                        inkCanvas.Height = h;
                    }

                    inkCanvas.Strokes.Clear();
                    var toRemove = inkCanvas.Children.OfType<FrameworkElement>()
                        .Where(ch => ch != _selectionBorder && !_resizeHandles.Contains(ch) && ch != _rotationHandle)
                        .ToList();
                    foreach (var child in toRemove) inkCanvas.Children.Remove(child);
                    inkCanvas.Background = Brushes.White;

                    string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                    currentField = System.IO.Path.Combine(baseDir, newItem.StrokesFileName);
                    currentObjectsFile = System.IO.Path.Combine(baseDir, newItem.ObjectsFileName);

                    await SaveActiveProjectAsync(false, false);
                }

                await SaveProjectsMetadataAsync();
                CloseOverlay_Click(null, null);
                ClearInputs();
            });
        }
    }
}
