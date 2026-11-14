using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Markup;
using System.Collections.Generic;
using System.Windows.Media.Imaging;
using System.Windows.Ink;

namespace WpfApp4
{
    public partial class MainWindow
    {
        private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (_documentBusy || _closeRequested) { e.Handled = true; return; }
            IInputElement focused = Keyboard.FocusedElement;

            // Проверяем, что фокус **не на TextBox**
            bool isFocusNotOnTextBox = !(focused is TextBox);
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.V && Settings.IsChecked != true)
            {
                if (Clipboard.ContainsImage())
                {
                    AddImageToCanvas(Clipboard.GetImage());
                }
                if (_clipboardBuffer.Count > 0)
                {
                    // 1. Снимаем текущее выделение (визуально)
                    SelectElement(null);
                    SelectElements(null);

                    // 2. Список для хранения новых объектов перед добавлением
                    List<UIElement> newlyCreatedItems = new List<UIElement>();

                    foreach (string xaml in _clipboardBuffer)
                    {
                        try
                        {
                            // А) Создаем копию из XAML
                            UIElement newElement = (UIElement)XamlReader.Parse(xaml);

                            // Б) Сдвигаем копию
                            double currentLeft = InkCanvas.GetLeft(newElement);
                            double currentTop = InkCanvas.GetTop(newElement);

                            if (double.IsNaN(currentLeft)) currentLeft = 0;
                            if (double.IsNaN(currentTop)) currentTop = 0;

                            InkCanvas.SetLeft(newElement, currentLeft + 20);
                            InkCanvas.SetTop(newElement, currentTop + 20);

                            // В) Восстанавливаем события (Ваш метод обработки клика)
                            AttachContextMenu((FrameworkElement)newElement);
                            MakeElementDraggable(newElement);
                            if (newElement is TextBox newBox)
                            {
                                // --- Начальное состояние при вставке ---
                                newBox.IsReadOnly = true;
                                newBox.Focusable = false;
                                newBox.Cursor = Cursors.SizeAll;
                                newBox.Background = Brushes.Transparent; // Чтобы кликалось везде, а не только по буквам

                                // --- Обработчики событий ---

                                // 1. Обновление ручки вращения при изменении размера текста
                                newBox.SizeChanged += (sender, args) =>
                                {
                                    if (_rotationHandle != null) // Проверка, что ручка существует
                                    {
                                        PositionHandle((FrameworkElement)_rotationHandle, newBox, new Point(0.5, 1), offsetY: 30);
                                    }
                                };

                                // 2. Остановка всплытия клика (чтобы InkCanvas не забирал фокус во время печати)
                                newBox.MouseLeftButtonDown += (s, args) =>
                                {
                                    if (!newBox.IsReadOnly)
                                    {
                                        args.Handled = true;
                                    }
                                };

                                // 3. Двойной клик — вход в режим редактирования
                                newBox.PreviewMouseDoubleClick += (s, args) =>
                                {
                                    newBox.IsReadOnly = false;
                                    newBox.Focusable = true;
                                    newBox.Cursor = Cursors.IBeam;
                                    newBox.Focus();

                                    // Ставим курсор туда, куда кликнули
                                    Point mousePoint = args.GetPosition(newBox);
                                    int charIndex = newBox.GetCharacterIndexFromPoint(mousePoint, true);

                                    if (charIndex >= 0) newBox.Select(charIndex, 0);
                                    else newBox.Select(newBox.Text.Length, 0);

                                    args.Handled = true;
                                };

                                // 4. Потеря фокуса — выход из режима редактирования
                                newBox.LostFocus += (s, args) =>
                                {
                                    newBox.IsReadOnly = true;
                                    newBox.Focusable = false;
                                    newBox.Cursor = Cursors.SizeAll;
                                    newBox.SelectionLength = 0;
                                };

                                // Добавляем в список созданных элементов
                                newlyCreatedItems.Add(newBox);
                            }
                            else
                            {
                                // Для обычных фигур (не текст)
                                EnableResizingForSelectedElement((FrameworkElement)newElement);
                                newlyCreatedItems.Add(newElement);
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show("Ошибка подготовки вставки: " + ex.Message);
                        }
                    }

                    // 3. Если удалось создать элементы, выполняем команду через менеджер
                    if (newlyCreatedItems.Count > 0)
                    {
                        // Создаем команду для пакетного добавления
                        var command = new AddBatchElementsCommand(inkCanvas, newlyCreatedItems);

                        // Выполняем (это добавит элементы на Canvas и запишет в стек Undo)
                        _history.ExecuteCommand(command);

                        // 4. Обновляем выделение на новые элементы
                        _selectedElements.AddRange(newlyCreatedItems);

                        // Если элемент один, обновляем и одиночную переменную для удобства
                        if (_selectedElements.Count == 1)
                        {
                            _selectedElement = _selectedElements[0];
                        }
                        UpdateLayout();
                       
                        SelectElement(_selectedElement);
                    }
                }
            }
            if (e.Key == Key.LeftShift || e.Key == Key.RightShift)
            {
                _isAddNewElement = true;
                isAngleSnapLine = true;
            }
            if (e.Key == Key.Delete && Settings.IsChecked != true)
            {
                DeleteSelectedElements();
            }
            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                if (e.Key == Key.Z)
                {
                    SelectElements(null);
                    SelectElement(null);
                    _history.Undo();
                    e.Handled = true; // Чтобы звук винды не пищал
                }
                else if (e.Key == Key.Y)
                {
                    SelectElements(null);
                    SelectElement(null);
                    _history.Redo();
                    e.Handled = true;
                }
            }
            if (e.Key == Key.C && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                _clipboardBuffer.Clear();

                // 2. Формируем единый список того, что нужно скопировать
                List<UIElement> itemsToCopy = new List<UIElement>();

                // Если есть мульти-выделение, берем его
                if (_selectedElements != null && _selectedElements.Count > 0)
                {
                    itemsToCopy.AddRange(_selectedElements);
                }
                // Если мульти-выделения нет, но есть один выделенный элемент
                else if (_selectedElement != null)
                {
                    itemsToCopy.Add(_selectedElement);
                }

                // 3. Сериализуем (превращаем в текст) каждый элемент
                foreach (var item in itemsToCopy)
                {
                    try
                    {
                        string xaml = XamlWriter.Save(item);
                        _clipboardBuffer.Add(xaml);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Ошибка копирования: " + ex.Message);
                    }
                }
            }
            if(e.Key == Key.Tab) 
            {
                if ((DateTime.Now - _lastTabPressTime).TotalMilliseconds < 800)
                {
                    e.Handled = true; // Блокируем нажатие
                    return;
                }

                // Обновляем время последнего нажатия
                _lastTabPressTime = DateTime.Now;
                
                // Ваша основная логика
                Settings.IsChecked = !Settings.IsChecked;
                ManageCanvas_Click(sender, e);
                ResetFocus();
                e.Handled = true;
            }
            if (e.Key == Key.F1 && !_isAddingUI && isFocusNotOnTextBox && Settings.IsChecked != true)
            {
                ResetFocus();
                ToggleDrawing_Click(sender, e);
                ToggleDrawBtn.IsChecked = true;
                e.Handled = true;
            }

            if (e.Key == Key.F2 && !_isAddingUI && isFocusNotOnTextBox && Settings.IsChecked != true)
            {
                ResetFocus();
                ToggleBrush_Click(sender, e);
                toggleClearButton.IsChecked = true;
                e.Handled = true;
            }

            if (e.Key == Key.F3 && !_isAddingUI && isFocusNotOnTextBox && Settings.IsChecked != true)
            {
                ResetFocus();
                ToggleClear_Click(sender, e);
                EraserBtn.IsChecked = true;
                e.Handled = true;
            }


            // ===== ЦИФРЫ =====

            if (isFocusNotOnTextBox && Settings.IsChecked != true)
            {
                if (e.Key == Key.D1 || e.Key == Key.NumPad1)
                {
                    Text.IsChecked = !Text.IsChecked;
                    Text.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }

                if (e.Key == Key.D2 || e.Key == Key.NumPad2)
                {
                    Square.IsChecked = !Square.IsChecked;
                    Square.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }

                if (e.Key == Key.D3 || e.Key == Key.NumPad3)
                {
                    Rectangle.IsChecked = !Rectangle.IsChecked;
                    Rectangle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }

                if (e.Key == Key.D4 || e.Key == Key.NumPad4)
                {
                    Ellipse.IsChecked = !Ellipse.IsChecked;
                    Ellipse.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }

                if (e.Key == Key.D5 || e.Key == Key.NumPad5)
                {
                    Triangle.IsChecked = !Triangle.IsChecked;
                    Triangle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }

                if (e.Key == Key.D6 || e.Key == Key.NumPad6)
                {
                    Line.IsChecked = !Line.IsChecked;
                    Line.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }

                if (e.Key == Key.D7 || e.Key == Key.NumPad7)
                {
                    PolyLine.IsChecked = !PolyLine.IsChecked;
                    PolyLine.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }
            }


            // ===== CTRL + КЛАВИШИ =====

            if (e.Key == Key.F && Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && Settings.IsChecked != true)
            {
                FillinginkCanvas.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }

            if (e.Key == Key.K && Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && Settings.IsChecked != true)
            {
                OpenDialogBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }

            if (e.Key == Key.S && Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && Settings.IsChecked != true)
            {
                sv.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }

            if (e.Key == Key.E && Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && Settings.IsChecked != true)
            {
                Export.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }

            if (e.Key == Key.H && Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && Settings.IsChecked != true)
            {
                ChangeSizeinkCanvas.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }

        }
        private void MainWindow_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.LeftShift || e.Key == Key.RightShift)
            {
                isAngleSnapLine = false;
                _isAddNewElement = false;
            }
        }
    }
}
