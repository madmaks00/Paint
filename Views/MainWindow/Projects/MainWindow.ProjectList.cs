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
using System.Threading.Tasks;

namespace WpfApp4
{
    public partial class MainWindow
    {
        private async void DeleteItem_Click(object sender, RoutedEventArgs e)
        {
            await RunDocumentOperationAsync(async () =>
            {
                // Получаем кнопку или пункт меню и данные из них
                if (sender is FrameworkElement element && element.DataContext is CanvasItem itemToDelete)
                {
                    // 1. Получаем текущий активный проект
                    var currentActiveProject = GetActiveProject();

                    // 2. ПРОВЕРКА: Если удаляемый проект равен текущему активному
                    if (currentActiveProject != null && currentActiveProject == itemToDelete)
                    {
                        MessageBox.Show("Нельзя удалить проект, который сейчас открыт.\nСначала откройте или создайте другой проект!",
                                        "Запрещено", MessageBoxButton.OK, MessageBoxImage.Error);
                        return; // Прерываем выполнение, ничего не удаляем
                    }

                    // 3. Если проверки пройдены, спрашиваем подтверждение
                    var result = MessageBox.Show($"Удалить проект \"{itemToDelete.Name}\"?",
                                                 "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                    if (result == MessageBoxResult.Yes)
                    {
                        // (Опционально) Здесь можно удалить и физические файлы с диска, чтобы не мусорить
                        try
                        {
                            string strokesPath = System.IO.Path.Combine(AppContext.BaseDirectory, itemToDelete.StrokesFileName);
                            string objectsPath = System.IO.Path.Combine(AppContext.BaseDirectory, itemToDelete.ObjectsFileName);
                            if (File.Exists(strokesPath)) File.Delete(strokesPath);
                            if (File.Exists(objectsPath)) File.Delete(objectsPath);
                        }
                        catch { /* Игнорируем ошибки удаления файлов */ }

                        // Удаляем из списка
                        Projects.Remove(itemToDelete);

                        // Сохраняем обновленный список (чтобы при перезапуске проект не вернулся)
                        await SaveProjectsMetadataAsync();
                    }
                }
            });
        }
        private void LoadProject_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = !_documentBusy && !_closeRequested &&
                NewCanvasOverlay?.Visibility != Visibility.Visible && CanvasListBox?.SelectedItem is CanvasItem;
            e.Handled = true;
        }

        private async void LoadProject_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            e.Handled = true;
            await LoadSelectedProjectAsync();
        }

        private async Task<bool> LoadSelectedProjectAsync()
        {
            if (_documentBusy || _closeRequested || NewCanvasOverlay.Visibility == Visibility.Visible ||
                CanvasListBox.SelectedItem is not CanvasItem item) return false;
            if (!await OpenProjectAsync(item)) return false;
            Settings.IsChecked = false;
            ToggleSidebar(false);
            ToggleDrawing_Click(null, null);
            ToggleDrawBtn.IsChecked = true;
            ResetFocus();
            return true;
        }
        private async void ProjectItem_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            // Проверяем, что событие пришло от элемента списка и внутри есть данные проекта
            if (sender is ListBoxItem item && item.DataContext is CanvasItem projectToLoad)
            {
                CanvasListBox.SelectedItem = projectToLoad;
                await LoadSelectedProjectAsync();
            }
        }
    }
}
