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

namespace WpfApp4
{
    public partial class MainWindow
    {
        private void MakeElementDraggable(UIElement element)
        {
            // Локальные переменные для состояния перетаскивания (как во второй функции)
            bool isDragging = false;
            Point dragStartMouse = new Point(0, 0);
            double dragStartLeft = 0;
            double dragStartTop = 0;

            // Переменные для Undo/Redo
            double originalLeftForUndo = 0;
            double originalTopForUndo = 0;

            InkCanvasEditingMode prevMode = inkCanvas.EditingMode;

            element.PreviewMouseLeftButtonDown += (s, e) =>
            {
                // 1. Исключение для TextBox
                if (element is TextBox tb && !tb.IsReadOnly) return;

                // 2. Инициализация (как в mouseLeftButtonDown у ручки)
                element.CaptureMouse();
                isDragging = true;

                dragStartMouse = e.GetPosition(inkCanvas);
                prevMode = inkCanvas.EditingMode;

                // Получаем текущие координаты
                dragStartLeft = InkCanvas.GetLeft(element);
                dragStartTop = InkCanvas.GetTop(element);

                if (double.IsNaN(dragStartLeft)) dragStartLeft = 0;
                if (double.IsNaN(dragStartTop)) dragStartTop = 0;

                // Сохраняем для истории
                originalLeftForUndo = dragStartLeft;
                originalTopForUndo = dragStartTop;

                e.Handled = true;
            };

            element.PreviewMouseMove += (s, e) =>
            {
                if (!isDragging) return;

                // 1. Вычисляем смещение
                Point currentMousePos = e.GetPosition(inkCanvas);
                Vector delta = currentMousePos - dragStartMouse;

                // 2. Считаем новые координаты
                double newLeft = Math.Round(dragStartLeft + delta.X, 1);
                double newTop = Math.Round(dragStartTop + delta.Y, 1);

                // --- Ограничиваем границами ---
                double w = (element as FrameworkElement)?.ActualWidth ?? 0;
                double h = (element as FrameworkElement)?.ActualHeight ?? 0;

                if (newLeft < 0) newLeft = 0;
                if (newTop < 0) newTop = 0;
                if (newLeft + w > inkCanvas.ActualWidth) newLeft = inkCanvas.ActualWidth - w;
                if (newTop + h > inkCanvas.ActualHeight) newTop = inkCanvas.ActualHeight - h;
                // -----------------------------

                // 3. Проверяем изменения
                bool posChanged = (Math.Abs(InkCanvas.GetLeft(element) - newLeft) > 0.01) ||
                                  (Math.Abs(InkCanvas.GetTop(element) - newTop) > 0.01);

                if (posChanged)
                {
                    // Применяем новые координаты к элементу
                    InkCanvas.SetLeft(element, newLeft);
                    InkCanvas.SetTop(element, newTop);

                    // Обновляем рамку выделения (общая для всех)
                    if (_selectionBorder != null && inkCanvas.Children.Contains(_selectionBorder))
                    {
                        InkCanvas.SetLeft(_selectionBorder, newLeft);
                        InkCanvas.SetTop(_selectionBorder, newTop);
                    }

                    // ============================================
                    // ЛОГИКА ОБНОВЛЕНИЯ РУЧЕК
                    // ============================================
                    if (_resizeHandles != null && _resizeHandles.Count > 0)
                    {
                        // --- ВАРИАНТ ДЛЯ ЛИНИИ ---
                        if (element is Line line)
                        {
                            // У линии должно быть минимум 2 ручки (Start и End)
                            if (_resizeHandles.Count >= 2)
                            {
                                // Приводим типы к Ellipse, так как ваша функция требует Ellipse
                                var startHandle = _resizeHandles[0] as Ellipse;
                                var endHandle = _resizeHandles[1] as Ellipse;

                                if (startHandle != null && endHandle != null)
                                {
                                    // Важный момент: Мы только что изменили InkCanvas.Left/Top.
                                    // Чтобы TransformToAncestor внутри функции сработал корректно 
                                    // и увидел новые координаты без задержки, вызываем UpdateLayout 
                                    // (либо надеемся, что WPF обновит дерево трансформаций на лету).
                                    // Если ручки будут "отставать" при быстром движении, раскомментируйте строчку ниже:
                                    // line.UpdateLayout(); 

                                    UpdateLineHandlePositions(line, startHandle, endHandle);
                                }
                            }
                        }
                        // --- ВАРИАНТ ДЛЯ ОСТАЛЬНЫХ (Прямоугольник, Картинка и т.д.) ---
                        else if (element is FrameworkElement targetFE)
                        {
                            Point[] positions = {
                    new Point(0, 0), new Point(0.5, 0), new Point(1, 0),
                    new Point(0, 0.5), new Point(1, 0.5),
                    new Point(0, 1), new Point(0.5, 1), new Point(1, 1)
                };

                            for (int i = 0; i < _resizeHandles.Count; i++)
                            {
                                var hr = _resizeHandles[i];
                                if (!inkCanvas.Children.Contains(hr)) continue;

                                if (i < positions.Length)
                                    PositionHandle(hr, targetFE, positions[i]);
                            }
                        }
                    }

                    // Ручка вращения (обычно для линий она не нужна, либо логика другая)
                    if (!(element is Line) && _rotationHandle != null && inkCanvas.Children.Contains((UIElement)_rotationHandle))
                    {
                        PositionHandle((FrameworkElement)_rotationHandle, (FrameworkElement)element, new Point(0.5, 1), offsetY: 30);
                    }
                }

                e.Handled = true;
            };

            element.PreviewMouseLeftButtonUp += (s, e) =>
            {
                if (isDragging && element.IsMouseCaptured)
                {
                    isDragging = false;
                    element.ReleaseMouseCapture();
                    inkCanvas.EditingMode = prevMode;

                    double finalLeft = InkCanvas.GetLeft(element);
                    double finalTop = InkCanvas.GetTop(element);
                    if (double.IsNaN(finalLeft)) finalLeft = 0;
                    if (double.IsNaN(finalTop)) finalTop = 0;

                    // Логика Undo/Redo
                    if (Math.Abs(finalLeft - originalLeftForUndo) > 0.1 || Math.Abs(finalTop - originalTopForUndo) > 0.1)
                    {
                        var cmd = new MoveElementCommand(element, originalLeftForUndo, originalTopForUndo, finalLeft, finalTop);
                        _history.ExecuteCommand(cmd);
                    }

                    // Здесь можно вызвать SelectElement один раз в конце, чтобы убедиться, что всё выровнено идеально,
                    // но визуально всё уже должно быть на месте.
                    //SelectElement(element);
                }

                // e.Handled = true; 
            };
        }
    }
}
