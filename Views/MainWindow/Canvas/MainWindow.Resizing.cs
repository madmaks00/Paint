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
        private void EnableResizingForSelectedElement(FrameworkElement target)
        {
            double cornerSize = 12; // Размер угловых кружков
            double sideWidth = 24;  // Длина вытянутой ручки
            double sideHeight = 8;  // Толщина вытянутой ручки
            bool hideHorizontalHandles = false;
            bool hideVerticalHandles = false;
            bool hideHorizontalHandlesSel = false;
            bool hideVerticalHandlesSel = false;
            // позиции для 8 ручек
            Point[] positions =
            {
                new Point(0, 0),  new Point(0.5, 0),  new Point(1, 0),
                new Point(0, 0.5),                    new Point(1, 0.5),
                new Point(0, 1),  new Point(0.5, 1),  new Point(1, 1)
            };

            foreach (var p in positions)
            {
                Point rel = p;
                FrameworkElement handle;

                // Определяем: это сторона или угол?
                bool isSideHorizontal = (rel.X == 0.5);
                bool isSideVertical = (rel.Y == 0.5);

                // Общие настройки стиля для всех ручек (чтобы не писать два раза)
                var borderBrush = new SolidColorBrush(Color.FromRgb(200, 200, 200)); // Светло-серая обводка
                var shadowEffect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = Colors.Black,
                    Direction = 270,    // Тень падает вниз
                    ShadowDepth = 1,    // Небольшой отступ
                    BlurRadius = 4,     // Мягкое размытие
                    Opacity = 0.3       // Полупрозрачность
                };

                if (isSideHorizontal || isSideVertical)
                {
                    // === КАПСУЛА (Rectangle) ===
                    var rect = new Rectangle
                    {
                        RadiusX = 4, // Чуть поменьше радиус для аккуратности
                        RadiusY = 4,

                        // Стиль
                        Fill = new SolidColorBrush(Colors.White),
                        Stroke = borderBrush,
                        StrokeThickness = 1, // Тонкая обводка
                        Effect = shadowEffect, // Тень

                        IsHitTestVisible = true
                    };

                    // Размеры капсулы
                    if (isSideHorizontal)
                    {
                        rect.Width = sideWidth;
                        rect.Height = sideHeight;
                    }
                    else
                    {
                        rect.Width = sideHeight;
                        rect.Height = sideWidth;
                    }

                    handle = rect;
                }
                else
                {
                    // === УГОЛ (Ellipse) ===
                    handle = new Ellipse
                    {
                        Width = cornerSize,
                        Height = cornerSize,

                        // Стиль
                        Fill = new SolidColorBrush(Colors.White),
                        Stroke = borderBrush,
                        StrokeThickness = 1, // Тонкая обводка
                        Effect = shadowEffect, // Тень

                        IsHitTestVisible = true
                    };
                }


                // 3. Курсоры (оставляем вашу логику, она правильная)
                if ((rel.X == 0.5 && rel.Y == 0) || (rel.X == 0.5 && rel.Y == 1))
                    handle.Cursor = Cursors.SizeNS;
                else if ((rel.X == 0 && rel.Y == 0.5) || (rel.X == 1 && rel.Y == 0.5))
                    handle.Cursor = Cursors.SizeWE;
                else if ((rel.X == 0 && rel.Y == 0) || (rel.X == 1 && rel.Y == 1))
                    handle.Cursor = Cursors.SizeNWSE;
                else
                    handle.Cursor = Cursors.SizeNESW;
                bool ishide = false;
                if (_selectedElement is FrameworkElement fe)
                {
                    hideHorizontalHandlesSel = fe.Width < 35;
                    hideVerticalHandlesSel = fe.Height < 35;
                }
                if (hideHorizontalHandlesSel && handle.Cursor == Cursors.SizeNS)
                    ishide = true;

                if (hideVerticalHandlesSel && handle.Cursor == Cursors.SizeWE) 
                    ishide = true;


                // 4. Добавляем на канвас
                inkCanvas.Children.Add(handle);
                Panel.SetZIndex(handle, Int32.MaxValue);
                _resizeHandles.Add(handle);
                handle.Visibility = ishide
                ? Visibility.Hidden
                : Visibility.Visible;
                // Позиционируем
                PositionHandle(handle, target, rel);

                // Handlers: сохраним состояние в Tag как ResizeInfo
                handle.PreviewMouseLeftButtonDown += (s, e) =>
                {
                    handle.CaptureMouse();
                    var info = new ResizeInfo
                    {
                        Start = e.GetPosition(inkCanvas),
                        InitLeft = InkCanvas.GetLeft(target),
                        InitTop = InkCanvas.GetTop(target),
                        InitWidth = double.IsNaN(target.Width) || target.Width == 0 ? target.ActualWidth : target.Width,
                        InitHeight = double.IsNaN(target.Height) || target.Height == 0 ? target.ActualHeight : target.Height,
                        Rel = rel
                    };
                    // корректируем NaN
                    if (double.IsNaN(info.InitLeft)) info.InitLeft = 0;
                    if (double.IsNaN(info.InitTop)) info.InitTop = 0;

                    handle.Tag = info;
                    e.Handled = true;
                };

                handle.PreviewMouseMove += (s, e) =>
                {
                    if (!handle.IsMouseCaptured) return;
                    var info = handle.Tag as ResizeInfo;
                    if (info == null) return;

                    Point current = e.GetPosition(inkCanvas);

                    // 1. Получаем угол поворота (в радианах)
                    double angleRad = 0;
                    if (target.RenderTransform is TransformGroup tg)
                    {
                        var rt = tg.Children.OfType<RotateTransform>().FirstOrDefault();
                        if (rt != null) angleRad = rt.Angle * Math.PI / 180.0;
                    }
                    else if (target.RenderTransform is RotateTransform rt)
                    {
                        angleRad = rt.Angle * Math.PI / 180.0;
                    }

                    // 2. Считаем дельту мыши в локальных координатах (с учетом поворота)
                    // Это позволяет узнать, насколько мы сдвинули мышь вдоль осей самой фигуры
                    Vector globalDelta = current - info.Start;

                    // Формула поворота вектора в обратную сторону
                    double cos = Math.Cos(-angleRad);
                    double sin = Math.Sin(-angleRad);
                    Vector localDelta = new Vector(
                        globalDelta.X * cos - globalDelta.Y * sin,
                        globalDelta.X * sin + globalDelta.Y * cos
                    );

                    // 3. Рассчитываем новые размеры
                    double newWidth = info.InitWidth;
                    double newHeight = info.InitHeight;

                    // deltaW/H - это изменение размера (+ или -)
                    double dW = 0;
                    double dH = 0;

                    // Горизонталь
                    if (info.Rel.X == 0) // Тянем левую грань
                    {
                        dW = -localDelta.X;
                    }
                    else if (info.Rel.X == 1) // Тянем правую грань
                    {
                        dW = localDelta.X;
                    }

                    // Вертикаль
                    if (info.Rel.Y == 0) // Тянем верхнюю грань
                    {
                        dH = -localDelta.Y;
                    }
                    else if (info.Rel.Y == 1) // Тянем нижнюю грань
                    {
                        dH = localDelta.Y;
                    }

                    // Применяем изменения к размерам
                    newWidth += dW;
                    newHeight += dH;

                    // Ограничение MIN_SIZE
                    if (newWidth < 35) { 
                        if(newWidth < 10)
                        {
                            dW += (10 - newWidth); 
                            newWidth = 10;
                        }
                        else
                        {
                            hideHorizontalHandles = true;
                        }
                    }
                    else
                    {
                        hideHorizontalHandles = false;
                    }
                    if (newHeight < 35) {
                        if (newHeight < 10)
                        {
                            dH += (10 - newHeight);
                            newHeight = 10;
                        }
                        else
                        {
                            hideVerticalHandles = true;
                        }
                    }
                    else { 
                        hideVerticalHandles = false; 
                    }
                    foreach (var rh in _resizeHandles)
                    {
                        bool hide = false;

                        if (hideHorizontalHandles && rh.Cursor == Cursors.SizeNS)
                            hide = true;

                        if (hideVerticalHandles && rh.Cursor == Cursors.SizeWE)
                            hide = true;

                        rh.Visibility = hide
                            ? Visibility.Hidden
                            : Visibility.Visible;
                    }


                    // 4. КОМПЕНСАЦИЯ ПОЗИЦИИ (Самое важное!)
                    // Нам нужно сдвинуть центр фигуры так, чтобы неподвижная сторона осталась на месте.

                    // Смещение центра в ЛОКАЛЬНЫХ координатах
                    double localCenterXShift = 0;
                    double localCenterYShift = 0;

                    if (info.Rel.X == 0) localCenterXShift = -dW / 2.0; // Лево: центр сдвигаем влево
                    else if (info.Rel.X == 1) localCenterXShift = dW / 2.0;  // Право: центр сдвигаем вправо

                    if (info.Rel.Y == 0) localCenterYShift = -dH / 2.0; // Верх
                    else if (info.Rel.Y == 1) localCenterYShift = dH / 2.0;  // Низ

                    // Теперь поворачиваем этот вектор смещения центра в ГЛОБАЛЬНЫЕ координаты
                    double realCos = Math.Cos(angleRad);
                    double realSin = Math.Sin(angleRad);

                    double globalShiftX = localCenterXShift * realCos - localCenterYShift * realSin;
                    double globalShiftY = localCenterXShift * realSin + localCenterYShift * realCos;

                    // Считаем новые Left и Top
                    // Формула: Старый_Pos - (Поправка_на_рост_от_центра) + (Реальный_сдвиг_центра)
                    // Поправка dW/2 нужна, т.к. InkCanvas.Left задает угол, а при RenderTransformOrigin=0.5 увеличение ширины сдвигает виз. центр вправо.

                    double newLeft = info.InitLeft - (dW / 2.0) + globalShiftX;
                    double newTop = info.InitTop - (dH / 2.0) + globalShiftY;

                    // Применяем
                    target.Width = newWidth;
                    target.Height = newHeight;
                    InkCanvas.SetLeft(target, newLeft);
                    InkCanvas.SetTop(target, newTop);

                    // Image fix
                    if (target is Image img)
                    {
                        img.Stretch = Stretch.Fill;
                    }

                    // Обновляем позицию ручек
                    // (Используем ваш существующий метод PositionHandle)
                    foreach (var h in _resizeHandles)
                    {
                        if (!inkCanvas.Children.Contains(h)) continue;
                        // Найдем индекс h в _resizeHandles, чтобы знать его position
                        int idx = _resizeHandles.IndexOf(h);
                        if (idx >= 0 && idx < positions.Length)
                            PositionHandle(h, target, positions[idx]);
                    }

                    // Если есть SelectionBorder
                    //if (_selectionBorder != null)
                    _selectionBorder.Width = newWidth;
                    _selectionBorder.Height = newHeight;
                    InkCanvas.SetLeft(_selectionBorder, newLeft);
                    InkCanvas.SetTop(_selectionBorder, newTop);
                    if (_rotationHandle != null && inkCanvas.Children.Contains(_rotationHandle))
                    {
                        PositionHandle((FrameworkElement)_rotationHandle, target, new Point(0.5, 1), offsetY: 30);
                    }
                    e.Handled = true;
                };

                handle.PreviewMouseLeftButtonUp += (s, e) =>
                {
                    if (handle.IsMouseCaptured) handle.ReleaseMouseCapture();

                    // --- НАЧАЛО: UNDO/REDO ЛОГИКА ---

                    // 1. Достаем начальные данные, которые мы сохранили в MouseDown
                    var info = handle.Tag as ResizeInfo;

                    if (info != null)
                    {
                        // 2. Получаем текущие (финальные) данные после изменения
                        double finalWidth = target.Width;
                        double finalHeight = target.Height;
                        double finalLeft = InkCanvas.GetLeft(target);
                        double finalTop = InkCanvas.GetTop(target);

                        // Защита от NaN (если вдруг размер не задан)
                        if (double.IsNaN(finalWidth)) finalWidth = target.ActualWidth;
                        if (double.IsNaN(finalHeight)) finalHeight = target.ActualHeight;
                        if (double.IsNaN(finalLeft)) finalLeft = 0;
                        if (double.IsNaN(finalTop)) finalTop = 0;

                        // 3. Проверяем, изменилось ли что-то реально (с небольшим допуском 0.1)
                        bool sizeChanged = Math.Abs(finalWidth - info.InitWidth) > 0.1 ||
                                           Math.Abs(finalHeight - info.InitHeight) > 0.1;

                        bool posChanged = Math.Abs(finalLeft - info.InitLeft) > 0.1 ||
                                          Math.Abs(finalTop - info.InitTop) > 0.1;

                        if (sizeChanged || posChanged)
                        {
                            // 4. Создаем команду и сохраняем в историю
                            var cmd = new ResizeElementCommand(
                                target,
                                info.InitWidth, info.InitHeight, info.InitLeft, info.InitTop, // Было
                                finalWidth, finalHeight, finalLeft, finalTop                  // Стало
                            );

                            _history.ExecuteCommand(cmd);
                        }
                    }
                    // --- КОНЕЦ: UNDO/REDO ЛОГИКА ---

                    handle.Tag = null;
                    e.Handled = true;
                };

                handle.MouseEnter += (s, e) =>
                {
                    var shape = (System.Windows.Shapes.Shape)s;
                    // Получаем кисть фигуры
                    var brush = shape.Fill as SolidColorBrush;

                    // Если вдруг кисть "заморожена" (системная), создаем новую
                    if (brush.IsFrozen)
                    {
                        brush = new SolidColorBrush(Colors.White);
                        shape.Fill = brush;
                    }

                    // Создаем анимацию цвета: к Синему за 0.2 секунды
                    var anim = new ColorAnimation
                    {
                        To = Colors.DodgerBlue, // Целевой цвет
                        Duration = TimeSpan.FromMilliseconds(125) // Время анимации
                    };

                    // Запускаем анимацию именно СВОЙСТВА ЦВЕТА внутри кисти
                    brush.BeginAnimation(SolidColorBrush.ColorProperty, anim);
                };

                // Анимация при уходе курсора
                handle.MouseLeave += (s, e) =>
                {
                    var shape = (System.Windows.Shapes.Shape)s;
                    var brush = shape.Fill as SolidColorBrush;

                    if (brush != null && !brush.IsFrozen)
                    {
                        // Анимация обратно к Белому
                        var anim = new ColorAnimation
                        {
                            To = Colors.White,
                            Duration = TimeSpan.FromMilliseconds(150)
                        };
                        brush.BeginAnimation(SolidColorBrush.ColorProperty, anim);
                    }
                };
            }
        }
        private void PositionHandle(FrameworkElement handle, FrameworkElement target, Point relPos, double offsetY = 0, double offsetX = 0)
        {
            // 1. Поворачиваем саму ручку (чтобы капсула наклонилась вместе с картинкой)
            double angle = 0;
            if (target.RenderTransform is TransformGroup tg)
            {
                var rt = tg.Children.OfType<RotateTransform>().FirstOrDefault();
                if (rt != null) angle = rt.Angle;
            }
            else if (target.RenderTransform is RotateTransform rt)
            {
                angle = rt.Angle;
            }

            // Устанавливаем поворот ручке
            handle.RenderTransformOrigin = new Point(0.5, 0.5);
            handle.RenderTransform = new RotateTransform(angle);
            double localX = relPos.X * target.ActualWidth;
            double localY = relPos.Y * target.ActualHeight;
            localX += offsetX;
            localY += offsetY;

            Point locationOnCanvas = target.TranslatePoint(new Point(localX, localY), inkCanvas);

            InkCanvas.SetLeft(handle, locationOnCanvas.X - handle.Width / 2);
            InkCanvas.SetTop(handle, locationOnCanvas.Y - handle.Height / 2);
        }
        private class ResizeInfo
        {
            public Point Start;       // начальная позиция мыши в канве
            public double InitLeft;
            public double InitTop;
            public double InitWidth;
            public double InitHeight;
            public Point Rel;         // относительная позиция ручки (0..1, 0.5 - середина)
        }
    }
}
