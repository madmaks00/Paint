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
using System.IO;
using System.Collections.ObjectModel;
using System.Reflection;

namespace WpfApp4
{
    public partial class MainWindow
    {
        private void InkCanvas_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_isAddingUI)
            {
                Point pos = e.GetPosition(inkCanvas);
                FrameworkElement shape = null;

                switch (_currentShapeType)
                {
                    case "Square":
                        shape = new Rectangle { Width = 100, Height = 100 };
                        Square.IsChecked = false;
                        break;

                    case "Rectangle":
                        shape = new Rectangle { Width = 160, Height = 100 };
                        Rectangle.IsChecked = false;
                        break;

                    case "Circle":
                        shape = new Ellipse { Width = 100, Height = 100 };
                        Ellipse.IsChecked = false;
                        break;
                    case "Triangle":
                        shape = new Polygon
                        {
                            Points = new PointCollection
                            {
                                new Point(0.5, 0),
                                new Point(1, 1),
                                new Point(0, 1)
                            },
                            Stretch = Stretch.Fill,
                            Width = 100,
                            Height = 100
                        };
                        Triangle.IsChecked = false;
                        break;

                    case "Line":
                        {
                            _isDrawingLine = true;
                            _startPoint = pos;

                            // 1. Создаем линию (пока точки в 0,0)
                            _currentDrawingLine = new Line
                            {
                                X1 = 0,
                                Y1 = 0,
                                X2 = 0,
                                Y2 = 0, // Изначально длина 0
                                Stroke = Brushes.Black,
                                StrokeThickness = 4,
                                StrokeStartLineCap = PenLineCap.Round,
                                StrokeEndLineCap = PenLineCap.Round
                            };

                            // 2. Ставим позицию на Canvas (левый верхний угол линии)
                            InkCanvas.SetLeft(_currentDrawingLine, _startPoint.X);
                            InkCanvas.SetTop(_currentDrawingLine, _startPoint.Y);
                            Panel.SetZIndex(_currentDrawingLine, 10);

                            // 3. Добавляем временно на канвас, чтобы видеть процесс рисования
                            inkCanvas.Children.Add(_currentDrawingLine);

                            // 4. Захватываем мышь, чтобы события Move шли даже если курсор выйдет за пределы
                            inkCanvas.CaptureMouse();
                            Line.IsChecked = false;
                            ToggleDrawBtn.IsChecked = true;
                            e.Handled = true;
                            return;
                        }
                    case "TextBox":
                        Point mousePosition = e.GetPosition(inkCanvas);

                        TextBox newBox = new TextBox
                        {
                            MinWidth = 150,
                            Text = "Ваш текст...",
                            Background = Brushes.Transparent,
                            FocusVisualStyle = null,
                            Foreground = Brushes.Black,
                            CaretBrush = Brushes.Black, // Убедитесь, что цвет каретки виден
                            FontSize = 16,
                            AcceptsReturn = true,
                            BorderThickness = new Thickness(0),

                            // === ВАЖНО: При создании сразу РАЗРЕШАЕМ писать ===
                            IsReadOnly = false,
                            Focusable = true,
                            Cursor = Cursors.IBeam,
                        };

                        InkCanvas.SetLeft(newBox, mousePosition.X);
                        InkCanvas.SetTop(newBox, mousePosition.Y);

                        inkCanvas.Children.Add(newBox);
                        AttachContextMenu(newBox);
                        newBox.UpdateLayout();

                        SelectElement(newBox);

                        // Сразу ставим фокус и выделяем весь текст
                        newBox.Focus();
                        newBox.SelectAll();

                        // Обновление ручек
                        newBox.SizeChanged += (sender, args) =>
                        {
                            PositionHandle((FrameworkElement)_rotationHandle, newBox, new Point(0.5, 1), offsetY: 30);
                        };

                        // =========================================================
                        // ГЛАВНЫЙ ФИКС: ОСТАНОВКА ВСПЛЫТИЯ КЛИКА
                        // =========================================================
                        newBox.MouseLeftButtonDown += (s, args) =>
                        {
                            // Если мы в режиме редактирования...
                            if (!newBox.IsReadOnly)
                            {
                                // ...значит TextBox уже обработал этот клик (поставил курсор).
                                // Останавливаем событие, чтобы InkCanvas не забрал фокус.
                                args.Handled = true;
                            }
                        };

                        // --- Логика двойного клика (Вход в режим) ---
                        newBox.PreviewMouseDoubleClick += (s, args) =>
                        {
                            newBox.IsReadOnly = false;
                            newBox.Focusable = true;
                            newBox.Cursor = Cursors.IBeam;

                            newBox.Focus();

                            // Умная установка курсора под мышку
                            Point mousePoint = args.GetPosition(newBox);
                            int charIndex = newBox.GetCharacterIndexFromPoint(mousePoint, true);

                            if (charIndex >= 0) newBox.Select(charIndex, 0);
                            else newBox.Select(newBox.Text.Length, 0);
                            args.Handled = true;
                        };

                        // --- Логика потери фокуса (Выход из режима) ---
                        newBox.LostFocus += (s, args) =>
                        {
                            newBox.IsReadOnly = true;
                            newBox.Focusable = false; // Превращаем в "картинку"
                            newBox.Cursor = Cursors.SizeAll;
                            newBox.SelectionLength = 0;
                            string oldTxt = _tempTextStart;
                            string newTxt = newBox.Text;

                            // Если текст реально изменился, добавляем в историю
                            if (oldTxt != newTxt)
                            {
                                var cmd = new EditTextCommand(newBox, oldTxt, newTxt);

                                // Используем ExecuteCommand, чтобы записать в стек.
                                // Примечание: Это присвоит t.Text = newTxt еще раз, но это не страшно.
                                _history.ExecuteCommand(cmd);
                            }
                        };
                        newBox.GotFocus += (s, e) =>
                        {
                            if (s is TextBox t)
                            {
                                _tempTextStart = t.Text; // Запоминаем, что было
                            }
                        };
                        // Подключаем перетаскивание
                        MakeElementDraggable(newBox);
                        _history.ExecuteCommand(new AddElementCommand(inkCanvas, newBox));
                        // Завершаем создание
                        inkCanvas.Cursor = Cursors.Arrow;
                        inkCanvas.EditingMode = InkCanvasEditingMode.None;
                        _isAddingUI = false;
                        _currentShapeType = null;
                        Mouse.OverrideCursor = null;
                        Text.IsChecked = false;
                        ToggleDrawBtn.IsChecked = true;
                        e.Handled = true;
                        return;
                }

                if (shape is Shape s)
                {
                    s.Fill = _currentFill;
                    s.Stroke = Brushes.Black;
                    s.StrokeThickness = 2;
                    AttachContextMenu(s);
                }
                ToggleDrawBtn.IsChecked = true;
                _isAddingUI = false;
                _currentShapeType = null;
                Mouse.OverrideCursor = null;
                InkCanvas.SetLeft(shape, pos.X - shape.Width / 2);
                InkCanvas.SetTop(shape, pos.Y - shape.Height / 2);
                Panel.SetZIndex(shape, 10);
                _history.ExecuteCommand(new AddElementCommand(inkCanvas, shape));
                shape.UpdateLayout();
                inkCanvas.Cursor = Cursors.Arrow;
                EnableResizingForSelectedElement(shape);
                MakeElementDraggable(shape);
                SelectElement(shape);
                e.Handled = true;
                return;
            }
            if (_isPolyLineMode)
            {
                Point clickPoint = e.GetPosition(inkCanvas);

                // 1. Если это ПЕРВАЯ точка (начало новой линии)
                if (_currentPolyLine == null)
                {
                    _currentPolyLine = new Polyline
                    {
                        Stroke = Brushes.Black,       // Или возьмите текущий цвет из вашей палитры
                        StrokeThickness = 2,          // Или возьмите текущую толщину
                        Fill = Brushes.Transparent,   // Ломаная обычно без заливки
                        Points = new PointCollection()
                    };

                    // Добавляем на холст визуально
                    inkCanvas.Children.Add(_currentPolyLine);
                }
                // 2. Добавляем точку в коллекцию
                _currentPolyLine.Points.Add(clickPoint);
                e.Handled = true;
                return;
            }
            // Проверяем сначала клик по элементу или по пустому месту
            DependencyObject clicked = e.OriginalSource as DependencyObject;

            // ====================================================================================
            // СЦЕНАРИЙ 1: КЛИК ПО РАМКЕ ВЫДЕЛЕНИЯ (ГРУППЕ)
            // ====================================================================================
            if (_selectionBorder != null && clicked == _selectionBorder)
            {
                // 1. "Простреливаем" рамку насквозь, чтобы узнать, что под ней
                _selectionBorder.IsHitTestVisible = false;
                Point hitPoint = e.GetPosition(inkCanvas);
                UIElement elementUnderMouse = null;

                VisualTreeHelper.HitTest(inkCanvas, null, new HitTestResultCallback((result) =>
                {
                    DependencyObject hitObject = result.VisualHit;
                    while (hitObject != null && hitObject != inkCanvas)
                    {
                        UIElement el = hitObject as UIElement;
                        // Ищем элемент, который лежит на канвасе, но не является рамкой
                        if (el != null && inkCanvas.Children.Contains(el) && el != _selectionBorder)
                        {
                            elementUnderMouse = el;
                            return HitTestResultBehavior.Stop;
                        }
                        hitObject = VisualTreeHelper.GetParent(hitObject);
                    }
                    return HitTestResultBehavior.Continue;
                }), new PointHitTestParameters(hitPoint));

                _selectionBorder.IsHitTestVisible = true; // Обязательно включаем обратно!

                // 2. Логика принятия решения
                bool isShiftDown = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;

                // Если под рамкой реально есть объект
                if (elementUnderMouse != null)
                {
                    bool isAlreadySelected = _selectedElements.Contains(elementUnderMouse) || _selectedElement == elementUnderMouse;

                    // Если зажат SHIFT — добавляем к выделению (если еще не выделен)
                    if (isShiftDown)
                    {
                        if (!isAlreadySelected)
                        {
                            List<UIElement> newSelectionGroup = new List<UIElement>(_selectedElements);
                            if (_selectedElements.Count == 0 && _selectedElement != null) newSelectionGroup.Add(_selectedElement);
                            newSelectionGroup.Add(elementUnderMouse);
                            SelectElements(newSelectionGroup);
                            e.Handled = true;
                            return;
                        }
                    }
                    // Если БЕЗ SHIFT — и кликнули по НЕ выделенному объекту внутри рамки -> выделяем ЕГО
                    else if (!isAlreadySelected)
                    {
                        _selectedElements.Clear();
                        SelectElement(elementUnderMouse);
                        e.Handled = true;
                        return;
                    }
                    else if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control && isAlreadySelected)
                    {
                        // 1. Создаем копию списка текущих выделенных элементов
                        List<UIElement> newSelectionList = new List<UIElement>(_selectedElements);

                        // На случай, если список пуст, но есть одиночное выделение (хотя при рамке список обычно полон)
                        if (newSelectionList.Count == 0 && _selectedElement != null)
                        {
                            newSelectionList.Add(_selectedElement);
                        }

                        // 2. Удаляем элемент, по которому кликнули
                        newSelectionList.Remove(elementUnderMouse);

                        // 3. Проверяем, что осталось
                        if (newSelectionList.Count == 0)
                        {
                            // Если ничего не осталось -> Снимаем выделение полностью
                            SelectElement(null);
                        }
                        else if (newSelectionList.Count == 1)
                        {
                            // Если остался ровно один элемент -> Переключаемся на одиночное выделение
                            // (Это уберет общую рамку группы и покажет рамку конкретного элемента)
                            SelectElement(newSelectionList[0]);
                        }
                        else
                        {
                            // Если осталось 2 и более -> Пересоздаем группу (рамка пересчитается)
                            SelectElements(newSelectionList);
                        }

                        // 4. ВАЖНО: Останавливаем обработку, чтобы не сработало перетаскивание (Drag) ниже
                        e.Handled = true;
                        return;
                    }
                }

                // 3. Если ничего специфичного не нашли или кликнули по уже выделенному -> перетаскивание
                _isDraggingElements = true;
                _lastMousePosition = e.GetPosition(inkCanvas);
                inkCanvas.CaptureMouse();
                _startDragPositions.Clear();

                if (_selectedElements.Count > 0)
                {
                    foreach (var el in _selectedElements)
                    {
                        double l = InkCanvas.GetLeft(el); if (double.IsNaN(l)) l = 0;
                        double t = InkCanvas.GetTop(el); if (double.IsNaN(t)) t = 0;
                        _startDragPositions[el] = new Point(l, t);
                    }
                }
                else if (_selectedElement != null)
                {
                    double l = InkCanvas.GetLeft(_selectedElement); if (double.IsNaN(l)) l = 0;
                    double t = InkCanvas.GetTop(_selectedElement); if (double.IsNaN(t)) t = 0;
                    _startDragPositions[_selectedElement] = new Point(l, t);
                }
                e.Handled = true;
                return;
            }

            // ====================================================================================
            // СЦЕНАРИЙ 2: ОБЫЧНЫЙ КЛИК (ПОИСК ОБЪЕКТА, КОГДА НЕТ РАМКИ ИЛИ КЛИК МИМО НЕЕ)
            // ====================================================================================
            while (clicked != null && clicked != inkCanvas)
            {
                // А. Если кликнули по ручкам управления (resize/rotate) - ничего не делаем, они сами обработают
                if ((_resizeHandles != null && _resizeHandles.Any(h => clicked == (DependencyObject)h))
                    || (_rotationHandle != null && clicked == _rotationHandle) || clicked==_selectedElement)
                {
                    return;
                }

                // Б. Если кликнули по ОБЪЕКТУ на канвасе
                if (clicked is UIElement uiEl && inkCanvas.Children.Contains(uiEl))
                {
                    // Игнорируем саму рамку, если вдруг на неё попали (хотя первый блок должен был перехватить)
                    if (uiEl == _selectionBorder)
                    {
                        clicked = VisualTreeHelper.GetParent(clicked);
                        continue;
                    }

                    bool isShiftDown = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;

                    if (isShiftDown)
                    {
                        // Логика мульти-выделения
                        List<UIElement> hitElements = new List<UIElement>();
                        if (_selectedElements.Count == 0 && _selectedElement != null) hitElements.Add(_selectedElement);
                        if (_selectedElements.Count > 0) hitElements.AddRange(_selectedElements);

                        hitElements.Add(uiEl);
                        hitElements = hitElements.Distinct().ToList(); // Убираем дубли

                        SelectElements(hitElements);
                    }
                    else
                    {
                        // ОБЫЧНОЕ ОДИНОЧНОЕ ВЫДЕЛЕНИЕ
                        _selectedElements.Clear();
                        SelectElement(uiEl);
                    }

                    // Сброс фокуса с текстбокса и передача канвасу, чтобы клавиши работали
                    Keyboard.ClearFocus(); 
                    inkCanvas.Focus();

                    e.Handled = true;
                    return;
                }

                clicked = VisualTreeHelper.GetParent(clicked);
            }

            // Если цикл закончился и мы ничего не нашли — значит клик был в ПУСТОТУ
            if (_selectedElement is TextBox tb)
            {
                if(tb.Text.Length == 0) {
                    inkCanvas.Children.Remove(_selectedElement);
                }
            } 
            SelectElement(null);

            inkCanvas.Focus();
            // 2) Проверяем — включён ли режим рамочного выделения
            if (inkCanvas.EditingMode != InkCanvasEditingMode.None)
                return;

            // 3) Начинаем рамку выделения
            startPoint = e.GetPosition(inkCanvas);

            adornerLayer = AdornerLayer.GetAdornerLayer(inkCanvas);
            selectionAdorner = new SelectionAdorner(inkCanvas);
            adornerLayer.Add(selectionAdorner);

            inkCanvas.CaptureMouse();
            e.Handled = true;
        }
        private void InkCanvas_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_isAddingUI)
            {
                Mouse.OverrideCursor = null;
                _isAddingUI = false;
                _currentShapeType = null;
                ToggleBrush_Click(sender, e);
                if (_activeToolButton != null)
                {
                    _activeToolButton.IsChecked = false;
                    _activeToolButton = null;
                }
                toggleClearButton.IsChecked = true;
                return;
            }
            if (_isPolyLineMode && _currentPolyLine != null)
            {
                // 1. Завершаем редактирование
                FinalizePolyLine();

                // 2. Предотвращаем появление стандартного меню InkCanvas (если оно есть)
                e.Handled = true;
            }
            DependencyObject clicked = e.OriginalSource as DependencyObject;
            if (_selectionBorder != null && clicked == _selectionBorder)
            {
                _isDraggingElements = true;
                _lastMousePosition = e.GetPosition(inkCanvas);
                inkCanvas.CaptureMouse();
                e.Handled = true;
                return;
            }
            while (clicked != null && clicked != inkCanvas)
            {
                // А. Если кликнули по РАМКЕ ВЫДЕЛЕНИЯ или РУЧКАМ изменения размера
                if ((_selectionBorder != null && clicked == _selectionBorder)
                    || (_resizeHandles != null && _resizeHandles.Any(h => clicked == (DependencyObject)h))
                    || (_rotationHandle != null && clicked == _rotationHandle))
                {
                    return;
                }

                // Б. Если кликнули по ОБЪЕКТУ на канвасе (TextBox, Line и т.д.)
                if (clicked is UIElement uiEl && inkCanvas.Children.Contains(uiEl))
                {
                    Keyboard.ClearFocus();
                    SelectElement(uiEl);
                    Keyboard.Focus(inkCanvas);
                    return;
                }

                clicked = VisualTreeHelper.GetParent(clicked);
            }
        }
        private void inkCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            // СЦЕНАРИЙ 1: ПЕРЕТАСКИВАНИЕ ОБЪЕКТОВ
            // Если включен режим перетаскивания (флаг ставится в MouseDown)
            if (_isDraggingElements && _selectedElements.Count > 0)
            {
                Point currentPos = e.GetPosition(inkCanvas);
                double deltaX = currentPos.X - _lastMousePosition.X;
                double deltaY = currentPos.Y - _lastMousePosition.Y;

                // 1. Двигаем синюю рамку выделения
                if (_selectionBorder != null)
                {
                    double currentLeft = InkCanvas.GetLeft(_selectionBorder);
                    double currentTop = InkCanvas.GetTop(_selectionBorder);
                    InkCanvas.SetLeft(_selectionBorder, currentLeft + deltaX);
                    InkCanvas.SetTop(_selectionBorder, currentTop + deltaY);
                }

                // 2. Двигаем ВСЕ выделенные объекты
                foreach (var el in _selectedElements)
                {
                    double elLeft = InkCanvas.GetLeft(el); if (double.IsNaN(elLeft)) elLeft = 0;
                    double elTop = InkCanvas.GetTop(el); if (double.IsNaN(elTop)) elTop = 0;

                    InkCanvas.SetLeft(el, elLeft + deltaX);
                    InkCanvas.SetTop(el, elTop + deltaY);
                }

                _lastMousePosition = currentPos;

                // Важно: если мы тащим объекты, мы точно не рисуем рамку выделения, поэтому выходим
                return;
            }
            if (_isDrawingLine && _currentDrawingLine != null)
            {
                var currentPos = e.GetPosition(inkCanvas);

                // Вычисляем смещение относительно точки старта
                // WPF Line поддерживает отрицательные координаты внутри себя, это нормально
                double newX2 = currentPos.X - _startPoint.X;
                double newY2 = currentPos.Y - _startPoint.Y;

                // (Опционально) Твоя логика SNAP (Shift) для прямых углов
                if (isAngleSnapLine) // Если у тебя есть такой флаг (например, при зажатом Shift)
                {
                    // Простая математика для привязки к 45 градусам
                    double angleRad = Math.Atan2(newY2, newX2);
                    double angleDeg = angleRad * 180 / Math.PI;
                    double step = 45.0;
                    double snappedDeg = Math.Round(angleDeg / step) * step;
                    double snappedRad = snappedDeg * Math.PI / 180;

                    double length = Math.Sqrt(newX2 * newX2 + newY2 * newY2);
                    newX2 = Math.Cos(snappedRad) * length;
                    newY2 = Math.Sin(snappedRad) * length;
                }

                _currentDrawingLine.X2 = newX2;
                _currentDrawingLine.Y2 = newY2;
            }
            // СЦЕНАРИЙ 2: РИСОВАНИЕ РАМКИ ВЫДЕЛЕНИЯ (Лассо)
            if (selectionAdorner != null)
            {
                Point pos = e.GetPosition(inkCanvas);
                Rect rect = new Rect(
                    Math.Min(startPoint.X, pos.X),
                    Math.Min(startPoint.Y, pos.Y),
                    Math.Abs(startPoint.X - pos.X),
                    Math.Abs(startPoint.Y - pos.Y));

                selectionAdorner.Update(rect);
            }
        }
        private void inkCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            // СЦЕНАРИЙ 1: ЗАВЕРШЕНИЕ ПЕРЕТАСКИВАНИЯ ОБЪЕКТОВ
            if (_isDraggingElements)
            {
                // 1. Освобождаем мышь и сбрасываем флаг (САМОЕ ВАЖНОЕ!)
                _isDraggingElements = false;
                inkCanvas.ReleaseMouseCapture();

                // 2. Логика Undo/Redo
                var finalPositions = new Dictionary<UIElement, Point>();
                bool hasChanges = false;

                foreach (var kvp in _startDragPositions)
                {
                    var el = kvp.Key;
                    var startPoint = kvp.Value;

                    double currentLeft = InkCanvas.GetLeft(el); if (double.IsNaN(currentLeft)) currentLeft = 0;
                    double currentTop = InkCanvas.GetTop(el); if (double.IsNaN(currentTop)) currentTop = 0;

                    finalPositions[el] = new Point(currentLeft, currentTop);

                    // Проверка на минимальный сдвиг (чтобы не сохранять микро-дрожание)
                    if (Math.Abs(startPoint.X - currentLeft) > 1 || Math.Abs(startPoint.Y - currentTop) > 1)
                    {
                        hasChanges = true;
                    }
                }

                if (hasChanges)
                {
                    // Мы передаем _startDragPositions. 
                    // Если мы исправили конструктор (Решение 1), то всё заработает.
                    // Если нет, то можно создать копию прямо тут:
                    // new Dictionary<UIElement, Point>(_startDragPositions)

                    var cmd = new MoveBatchElementsCommand(_startDragPositions, finalPositions);
                    _history.ExecuteCommand(cmd);
                }

                _startDragPositions.Clear();
                return; // Выходим, чтобы не сработала логика выделения рамкой
            }
            if (_isDrawingLine && _currentDrawingLine != null)
            {
                // 1. Освобождаем мышь
                inkCanvas.ReleaseMouseCapture();
                _isDrawingLine = false;

                // 2. Финализируем линию
                // Важно: так как мы уже добавили линию в Children в событии Down,
                // нужно решить, как работает твой AddElementCommand.

                // ВАРИАНТ А: Если AddElementCommand сама добавляет элемент в Children:
                inkCanvas.Children.Remove(_currentDrawingLine); // Удаляем временную
                _history.ExecuteCommand(new AddElementCommand(inkCanvas, _currentDrawingLine)); // Команда добавляет обратно "официально"

                // ВАРИАНТ Б: Если AddElementCommand просто запоминает, что элемент уже есть:
                // _history.ExecuteCommand(new ElementCreatedCommand(inkCanvas, _currentDrawingLine));

                // 3. Навешиваем твои функции
                _currentDrawingLine.UpdateLayout();
                MakeElementDraggable(_currentDrawingLine);
                AttachContextMenu(_currentDrawingLine);
                SelectElement(_currentDrawingLine); // Это вызовет AddLineHandles

                // Сброс состояния UI
                _isAddingUI = false;
                _currentShapeType = null;
                Mouse.OverrideCursor = null;
                inkCanvas.Cursor = Cursors.Arrow;

                _currentDrawingLine = null; // Очищаем ссылку
            }
            // СЦЕНАРИЙ 2: ЗАВЕРШЕНИЕ РИСОВАНИЯ РАМКИ ВЫДЕЛЕНИЯ
            if (selectionAdorner != null)
            {
                // 1. Освобождаем мышь
                inkCanvas.ReleaseMouseCapture();

                // 2. Вычисляем прямоугольник
                Point endPoint = e.GetPosition(inkCanvas);
                Rect selectionRect = new Rect(
                    Math.Min(startPoint.X, endPoint.X),
                    Math.Min(startPoint.Y, endPoint.Y),
                    Math.Abs(startPoint.X - endPoint.X),
                    Math.Abs(startPoint.Y - endPoint.Y));

                // 3. Удаляем визуальную рамку
                adornerLayer.Remove(selectionAdorner);
                selectionAdorner = null;

                // 4. Проверка площади (UX совет: 2000 пикселей это много, квадратик 45x45. 
                // Если юзер обведет маленькую иконку, она не выделится. Лучше хотя бы > 50)
                if ((selectionRect.Width * selectionRect.Height) < 50)
                {
                    // Сбрасываем выделение при клике в пустоту (если это было просто клик)
                    SelectElement(null);
                    _selectedElements.Clear();
                    return;
                }

                // 5. Ищем элементы внутри
                List<UIElement> hitElements = new List<UIElement>();

                foreach (var child in inkCanvas.Children)
                {
                    if (child == _selectionBorder) continue;
                    if (_resizeHandles != null && _resizeHandles.Contains(child)) continue;
                    if (child == _rotationHandle) continue; // Ручку поворота тоже не выделяем

                    if (child is UIElement uiElement)
                    {
                        // Проверка попадания (Geometry hit test лучше, но Rect тоже сойдет)
                        GeneralTransform transform = uiElement.TransformToAncestor(inkCanvas);
                        Rect elementBounds = new Rect(new Point(0, 0), uiElement.RenderSize);
                        Rect transformedBounds = transform.TransformBounds(elementBounds);

                        if (selectionRect.IntersectsWith(transformedBounds))
                        {
                            hitElements.Add(uiElement);
                        }
                    }
                }

                // 6. Применяем выделение
                SelectElements(hitElements);
            }
        }
        private void FinalizePolyLine()
        {
            if (_currentPolyLine == null || _currentPolyLine.Points.Count == 0) return;

            // --- 1. НОРМАЛИЗАЦИЯ КООРДИНАТ ---
            // Находим "bounding box" (границы) нарисованной фигуры
            double minX = double.MaxValue;
            double minY = double.MaxValue;

            foreach (var p in _currentPolyLine.Points)
            {
                if (p.X < minX) minX = p.X;
                if (p.Y < minY) minY = p.Y;
            }

            // Если фигура где-то далеко, сдвигаем все её точки к 0,0
            if (minX > 0 || minY > 0)
            {
                for (int i = 0; i < _currentPolyLine.Points.Count; i++)
                {
                    Point oldP = _currentPolyLine.Points[i];
                    _currentPolyLine.Points[i] = new Point(oldP.X - minX, oldP.Y - minY);
                }

                // А саму фигуру сдвигаем на холсте в точку, где она и была
                InkCanvas.SetLeft(_currentPolyLine, minX);
                InkCanvas.SetTop(_currentPolyLine, minY);
            }
            // ------------------------------------

            // 2. Привязываем логику выделения
            MakeElementDraggable(_currentPolyLine);
            AttachContextMenu(_currentPolyLine);

            // 3. Undo/Redo (Удаляем временную и добавляем через команду)
            inkCanvas.Children.Remove(_currentPolyLine);

            var cmd = new AddElementCommand(inkCanvas, _currentPolyLine);
            _history.ExecuteCommand(cmd);

            // 4. Сброс
            _currentPolyLine = null;
            _isPolyLineMode = false;
            ToggleDrawBtn.IsChecked = true;
            inkCanvas.Cursor = Cursors.Arrow;
            inkCanvas.EditingMode = InkCanvasEditingMode.None;
        }
        // Вспомогательная функция проверки цвета
        private bool CheckColor(byte[] pixels, int pixelIdx, byte r, byte g, byte b, byte a, int tolerance)
        {
            int byteIdx = pixelIdx * 4;
            // Pbgra32: B, G, R, A
            byte cb = pixels[byteIdx];
            byte cg = pixels[byteIdx + 1];
            byte cr = pixels[byteIdx + 2];
            byte ca = pixels[byteIdx + 3];

            return Math.Abs(cr - r) <= tolerance &&
                   Math.Abs(cg - g) <= tolerance &&
                   Math.Abs(cb - b) <= tolerance &&
                   Math.Abs(ca - a) <= tolerance;
        }
        private void AddImageToCanvas(BitmapSource bitmap)
        {
            bitmap = SnapshotBitmap(bitmap);
            Image img = new Image
            {
                Source = bitmap,
                Width = bitmap.PixelWidth,
                Height = bitmap.PixelHeight,
                Stretch = Stretch.Uniform,
                Cursor = Cursors.SizeAll,
                IsHitTestVisible = true
            };
            AttachContextMenu(img);
            Point cursorPos = Mouse.GetPosition(inkCanvas);

            InkCanvas.SetLeft(img, cursorPos.X - (img.Width / 2));
            InkCanvas.SetTop(img, cursorPos.Y - (img.Height / 2));
            Panel.SetZIndex(img, 100);
            // ВАЖНО: Перетаскивание настраиваем ДО добавления, чтобы оно сохранялось
            MakeElementDraggable(img);
            SelectElement(img);
            // 2. ВМЕСТО inkCanvas.Children.Add(img);
            // Мы создаем команду и отдаем её менеджеру
            ResetFocus();
            ToggleDrawing_Click(null, null);
            ToggleDrawBtn.IsChecked = true;
            var command = new AddElementCommand(inkCanvas, img);
            _history.ExecuteCommand(command);

            // ExecuteCommand сама вызовет .Add(), поэтому вручную добавлять не надо
        }
    }
}
