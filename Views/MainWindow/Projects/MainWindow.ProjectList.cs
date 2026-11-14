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
        private async void LoadItem_Click(object sender, RoutedEventArgs e)
        {
            CanvasItem targetItem = null;

            // 2. Если клик был по большой кнопке "Загрузить" (берем выбранный в списке)
            if (CanvasListBox.SelectedItem is CanvasItem selectedItem)
            {
                targetItem = selectedItem;
            }

            // Вызываем логику открытия
            if (targetItem != null)
            {
                await OpenProjectAsync(targetItem);
            }
            else
            {
                MessageBox.Show("Сначала выберите проект из списка!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        private async void ProjectItem_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            // Проверяем, что событие пришло от элемента списка и внутри есть данные проекта
            if (sender is ListBoxItem item && item.DataContext is CanvasItem projectToLoad)
            {
                // Вызываем ваш метод открытия проекта
                // (Убедитесь, что у вас есть этот метод из предыдущих шагов)
                await OpenProjectAsync(projectToLoad);

                // Или, если вы хотите использовать логику кнопки "Загрузить":
                // LoadItem_Click(sender, null);
            }
        }
    }
}
