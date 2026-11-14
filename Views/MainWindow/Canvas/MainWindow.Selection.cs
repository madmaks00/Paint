using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Data;
using System.Diagnostics;
using System.Globalization;
using System.Windows.Markup;
using System.Collections.Generic;
using System.Windows.Media.Imaging;
using System.Windows.Ink;

namespace WpfApp4
{
    public partial class MainWindow
    {
        private void SelectElement(UIElement el)
        {
            // 1. Очистка старых элементов выделения
            if (_selectionBorder != null)
            {
                inkCanvas.Children.Remove(_selectionBorder);
                _selectionBorder = null;
            }

            foreach (var handle in _resizeHandles)
                inkCanvas.Children.Remove(handle);
            _resizeHandles.Clear();

            if (_rotationHandle != null)
            {
                inkCanvas.Children.Remove(_rotationHandle);
                _rotationHandle = null;
            }

            _selectedElement = el;
            if (el == null)
            {
                Transformation.IsEnabled = false;
                Transformation.Opacity = 0.35;
                return;
            }
            Transformation.IsEnabled = true;
            Transformation.Opacity = 1;
            // --- СЛУЧАЙ 1: ЛИНИЯ (Требует особой обработки точек) ---
            if (el is Line line)
            {
                AddLineHandles(line);
                return;
            }

            // --- СЛУЧАЙ 2: ВСЕ ОСТАЛЬНЫЕ ЭЛЕМЕНТЫ (Polyline, Rectangle, TextBox...) ---
            if (el is FrameworkElement fe)
            {
                double left = InkCanvas.GetLeft(fe);
                if (double.IsNaN(left)) left = 0;

                double top = InkCanvas.GetTop(fe);
                if (double.IsNaN(top)) top = 0;

                _selectionBorder = new Border
                {
                    // Убираем явную установку Width/Height, используем Binding ниже
                    BorderThickness = new Thickness(2),
                    BorderBrush = Brushes.DodgerBlue,
                    IsHitTestVisible = false,
                    RenderTransformOrigin = new Point(0.5, 0.5)
                };

                Binding widthBinding = new Binding("ActualWidth") { Source = fe, Mode = BindingMode.OneWay };
                _selectionBorder.SetBinding(Border.WidthProperty, widthBinding);

                Binding heightBinding = new Binding("ActualHeight") { Source = fe, Mode = BindingMode.OneWay };
                _selectionBorder.SetBinding(Border.HeightProperty, heightBinding);

                // ----------------------------------------

                // Синхронизация поворота
                var rt = GetOrCreateRotateTransform(fe);
                EnsureRotateTransformExistsOn(_selectionBorder, rt);

                // Добавление на холст
                inkCanvas.Children.Add(_selectionBorder);
                InkCanvas.SetLeft(_selectionBorder, left);
                InkCanvas.SetTop(_selectionBorder, top);

                // Устанавливаем Z-Index, чтобы рамка была поверх всего
                Panel.SetZIndex(_selectionBorder, Int32.MaxValue - 1);

                // Добавляем ручки
                if (fe is Polyline poly)
                {
                    AddRotationHandle(poly);
                }
                else if(fe is TextBox tb)
                {
                    AddRotationHandle(tb);
                }
                else {
                    EnableResizingForSelectedElement(fe);
                    AddRotationHandle(fe);
                }
            }
        }
        public void SelectElements(List<UIElement> elements)
        {
            SelectElement(null);
            // 1. Очистка старых визуальных элементов
            if (_selectionBorder != null)
            {
                inkCanvas.Children.Remove(_selectionBorder);
                _selectionBorder = null;
            }
            foreach (var handle in _resizeHandles) inkCanvas.Children.Remove(handle);
            _resizeHandles.Clear();

            if (_rotationHandle != null)
            {
                inkCanvas.Children.Remove(_rotationHandle);
                _rotationHandle = null;
            }


            // Обновляем список текущих выделенных объектов
            _selectedElements = elements ?? new List<UIElement>();

            // Если ничего не выделено
            if (_selectedElements.Count == 0) return;

            // 2. Логика для ОДНОГО элемента (Ваш старый код, чуть адаптированный)
            if (_selectedElements.Count == 1)
            {
                SelectElement(_selectedElements[0]);
                return;
            }

            // 3. Логика для МНОЖЕСТВЕННОГО выбора (ГРУППА)

            // Считаем общие границы (Bounding Box)
            double minX = double.MaxValue;
            double minY = double.MaxValue;
            double maxX = double.MinValue;
            double maxY = double.MinValue;

            foreach (var el in _selectedElements)
            {
                var fe = el as FrameworkElement;
                if (fe == null) continue;

                // 1. Получаем базовые координаты и размеры
                double left = InkCanvas.GetLeft(fe);
                if (double.IsNaN(left)) left = 0;

                double top = InkCanvas.GetTop(fe);
                if (double.IsNaN(top)) top = 0;

                double width = fe.Width;
                double height = fe.Height;
                // Если размеры Auto (NaN), берем фактические отрисованные
                if (double.IsNaN(width)) width = fe.RenderSize.Width;
                if (double.IsNaN(height)) height = fe.RenderSize.Height;

                // 2. Получаем угол поворота через вашу функцию
                // Ваша функция также устанавливает RenderTransformOrigin в (0.5, 0.5),
                // что означает поворот вокруг центра объекта.
                var rotateTransform = GetOrCreateRotateTransform(fe);
                double angle = rotateTransform.Angle;

                // 3. Вычисляем центр объекта (точка вращения)
                double centerX = left + (width / 2.0);
                double centerY = top + (height / 2.0);

                // 4. Формируем исходный прямоугольник
                Rect originalRect = new Rect(left, top, width, height);

                if (Math.Abs(angle) > 0.01)
                {
                    // Создаем матрицу трансформации: поворот на 'angle' вокруг 'center'
                    Matrix mat = Matrix.Identity;
                    mat.RotateAt(angle, centerX, centerY);

                    // Трансформируем прямоугольник. 
                    // Метод Rect.Transform возвращает "Axis Aligned Bounding Box" (AABB) — 
                    // то есть новую выровненную рамку, которая полностью вмещает повернутый объект.
                    Rect transformedBounds = Rect.Transform(originalRect, mat);

                    // Обновляем глобальные min/max
                    if (transformedBounds.Left < minX) minX = transformedBounds.Left;
                    if (transformedBounds.Top < minY) minY = transformedBounds.Top;
                    if (transformedBounds.Right > maxX) maxX = transformedBounds.Right;
                    if (transformedBounds.Bottom > maxY) maxY = transformedBounds.Bottom;
                }
                else
                {
                    // Если поворота нет, используем стандартную логику (экономим ресурсы)
                    if (left < minX) minX = left;
                    if (top < minY) minY = top;
                    if (left + width > maxX) maxX = left + width;
                    if (top + height > maxY) maxY = top + height;
                }
            }

            // Проверка на случай, если ничего не выбрано
            if (minX == double.MaxValue)
            {
                minX = 0; minY = 0; maxX = 0; maxY = 0;
            }

            double groupWidth = maxX - minX;
            double groupHeight = maxY - minY;

            // Создаем контейнер для рамки
            _selectionBorder = new Border
            {
                Width = groupWidth,
                Height = groupHeight,
                BorderThickness = new Thickness(0), // Убираем границу у самого контейнера
                Background = Brushes.Transparent,   // Прозрачный фон, чтобы ловить клики внутри
                IsHitTestVisible = true,            // Позволяет перетаскивать группу, хватая за пустое место

                // ВНУТРЬ кладем Rectangle, так как только у него есть пунктир (StrokeDashArray)
                Child = new Rectangle
                {
                    Stroke = Brushes.DodgerBlue,
                    StrokeThickness = 1.5,

                    // Числа означают: 4 пикселя линия, 2 пикселя пробел. Можете менять под себя.
                    StrokeDashArray = new DoubleCollection { 4, 2 },

                    SnapsToDevicePixels = true, // Делает линию четкой, без размытия
                    Stretch = Stretch.Fill
                }
            };

            // Добавляем штриховку, чтобы отличалось от одиночного выделения (опционально)
            inkCanvas.Children.Add(_selectionBorder);
            InkCanvas.SetLeft(_selectionBorder, minX);
            InkCanvas.SetTop(_selectionBorder, minY);
            Panel.SetZIndex(_selectionBorder, Int32.MaxValue - 1);
        }
        private void DeleteSelectedElements()
        {
            // 1. Собираем список того, что нужно удалить
            List<UIElement> itemsToDelete = new List<UIElement>();

            if (_selectedElements != null && _selectedElements.Count > 0)
            {
                itemsToDelete.AddRange(_selectedElements);
            }
            else if (_selectedElement != null)
            {
                itemsToDelete.Add(_selectedElement);
            }

            // Если удалять нечего — выходим
            if (itemsToDelete.Count == 0) return;

            // --- ИЗМЕНЕНИЕ ЗДЕСЬ ---
            // 2. Вместо ручного удаления вызываем команду Undo/Redo
            // Команда САМА удалит элементы внутри метода Execute()
            var cmd = new RemoveBatchElementsCommand(inkCanvas, itemsToDelete);
            _history.ExecuteCommand(cmd);
            // -----------------------

            // 3. Удаляем визуальную обвязку (рамку, ручки) - Твой код без изменений
            if (_selectionBorder != null)
            {
                inkCanvas.Children.Remove(_selectionBorder);
                _selectionBorder = null;
            }

            if (_resizeHandles != null)
            {
                foreach (var handle in _resizeHandles)
                    inkCanvas.Children.Remove(handle);
                _resizeHandles.Clear();
            }

            // Удалить ручку поворота, если была
            if (_rotationHandle != null)
            {
                inkCanvas.Children.Remove(_rotationHandle);
                _rotationHandle = null;
            }

            // 4. Очищаем переменные памяти
            _selectedElements?.Clear();
            _selectedElement = null;
        }
        private void ResetFocus()
        {
            SelectElement(null);
            SelectElements(null);
            Keyboard.ClearFocus();
            inkCanvas.Focus();
        }
    }
}
