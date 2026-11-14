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
        void AttachContextMenu(FrameworkElement element)
        {
            ContextMenu menu = new ContextMenu();

            // --- А. ЕСЛИ ЭТО ФИГУРА (Rectangle, Ellipse, Polygon, Line) ---
            if (element is Shape shape)
            {
                // 1. ЗАЛИВКА и ТОЛЩИНА КОНУТРА (Только если это НЕ Линия)
                if (!(shape is Line))
                {
                    MenuItem fillItem = new MenuItem { Header = "Заливка", Icon = CreateVectorIcon(Icons.Brush) };
                    fillItem.Items.Add(CreateColorPaletteCompact((newBrush) =>
                    {
                        var oldBrush = shape.Fill;
                        var cmd = new ChangeFillCommand(shape, oldBrush, newBrush);
                        _history.ExecuteCommand(cmd);
                    }));
                    menu.Items.Add(fillItem);

                    MenuItem thicknessItem = new MenuItem { Header = "Толщина контура" };
                    thicknessItem.Items.Add(CreateSliderItem(shape.StrokeThickness, 0, 20, (newVal) =>
                    {
                        var oldVal = shape.StrokeThickness;
                        if (Math.Abs(oldVal - newVal) > 0.01)
                        {
                            var cmd = new ChangeThicknessCommand(shape, oldVal, newVal);
                            _history.ExecuteCommand(cmd);
                        }
                    }));
                    menu.Items.Add(thicknessItem);
                }

                // 2. ЦВЕТ КОНТУРА (Есть у всех фигур, включая Линию)
                MenuItem strokeItem = new MenuItem { Header = "Цвет контура", Icon = CreateVectorIcon(Icons.Pen) };
                strokeItem.Items.Add(CreateColorPaletteCompact((newBrush) =>
                {
                    var oldBrush = shape.Stroke;
                    var cmd = new ChangeStrokeCommand(shape, oldBrush, newBrush);
                    _history.ExecuteCommand(cmd);
                }));
                menu.Items.Add(strokeItem);
                menu.Items.Add(new Separator());
            }

            // --- Б. ЕСЛИ ЭТО ТЕКСТ (TextBox или TextBlock) ---
            else if (element is TextBox || element is TextBlock)
            {
                Action<SolidColorBrush> setForeground = null;
                Action<SolidColorBrush> setBackground = null;
                Action<double> setFontSize = null;
                Action<FontFamily> setFontFamily = null;
                Action<FontWeight> setFontWeight = null;
                Action<FontStyle> setFontStyle = null;

                double currentSize = 12;

                if (element is TextBox tb)
                {
                    currentSize = tb.FontSize;
                    setForeground = (b) => {
                        // Undo/Redo можно добавить и сюда аналогично ChangeFillCommand, создав ChangeTextPropCommand
                        tb.Foreground = b;
                    };
                    setBackground = (b) => tb.Background = b;
                    setFontSize = (v) => tb.FontSize = v;
                    setFontFamily = (f) => tb.FontFamily = f;
                    setFontWeight = (w) => tb.FontWeight = w;
                    setFontStyle = (s) => tb.FontStyle = s;
                }
                else if (element is TextBlock tbl)
                {
                    currentSize = tbl.FontSize;
                    setForeground = (b) => tbl.Foreground = b;
                    setBackground = (b) => tbl.Background = b;
                    setFontSize = (v) => tbl.FontSize = v;
                    setFontFamily = (f) => tbl.FontFamily = f;
                    setFontWeight = (w) => tbl.FontWeight = w;
                    setFontStyle = (s) => tbl.FontStyle = s;

                    MenuItem textEditItem = new MenuItem { Header = "Изменить текст", Icon = CreateVectorIcon(Icons.Edit) };
                    TextBox input = new TextBox
                    {
                        Text = tbl.Text,
                        Width = 160,
                        Background = new SolidColorBrush(Color.FromRgb(45, 45, 48)),
                        Foreground = Brushes.White,
                        BorderThickness = new Thickness(0),
                        Padding = new Thickness(5)
                    };
                    input.TextChanged += (s, e) => tbl.Text = input.Text;
                    textEditItem.Items.Add(input);
                    menu.Items.Add(textEditItem);
                }

                MenuItem fgItem = new MenuItem { Header = "Цвет текста", Icon = CreateVectorIcon(Icons.Brush) };
                fgItem.Items.Add(CreateColorPaletteCompact(setForeground));
                menu.Items.Add(fgItem);

                MenuItem bgItem = new MenuItem { Header = "Цвет фона", Icon = CreateVectorIcon(Icons.TextBackground) };
                bgItem.Items.Add(CreateColorPaletteCompact(setBackground));
                menu.Items.Add(bgItem);

                menu.Items.Add(new Separator());

                MenuItem fontItem = new MenuItem { Header = "Шрифт", Icon = CreateVectorIcon(Icons.Font) };
                fontItem.Items.Add(CreateFontSelector(setFontFamily));
                menu.Items.Add(fontItem);

                MenuItem styleItem = new MenuItem { Header = "Стиль" };
                styleItem.Items.Add(CreateMenuItem("Жирный", Icons.Bold, () =>
                    setFontWeight(element.GetValue(TextBlock.FontWeightProperty).Equals(FontWeights.Bold) ? FontWeights.Normal : FontWeights.Bold)
                ));
                styleItem.Items.Add(CreateMenuItem("Курсив", Icons.Italic, () =>
                    setFontStyle(element.GetValue(TextBlock.FontStyleProperty).Equals(FontStyles.Italic) ? FontStyles.Normal : FontStyles.Italic)
                ));
                menu.Items.Add(styleItem);

                MenuItem sizeItem = new MenuItem { Header = "Размер шрифта" };
                sizeItem.Items.Add(CreateSliderItem(currentSize, 8, 72, setFontSize));
                menu.Items.Add(sizeItem);

                menu.Items.Add(new Separator());
            }

            else if (element is Image img)
            {
                // Пункт "Установить на фон"
                MenuItem setBgItem = new MenuItem { Header = "Установить на фон" };

                // Если у вас есть иконка картинки в Icons, добавьте её:
                // setBgItem.Icon = CreateVectorIcon(Icons.Image); 

                setBgItem.Click += (s, e) =>
                {
                    if (img.Source != null)
                    {
                        // Создаем кисть из изображения
                        var imageBrush = new ImageBrush(img.Source);

                        // Настройка растяжения (UniformToFill - заполнить всё, обрезав лишнее)
                        imageBrush.Stretch = Stretch.UniformToFill;
                        imageBrush.Opacity = 1.0;

                        // Создаем и выполняем команду (с поддержкой Ctrl+Z)
                        // Предполагается, что MyInkCanvas доступен в этом классе
                        var cmd = new SetBackgroundCommand(inkCanvas, imageBrush);
                        _history.ExecuteCommand(cmd);
                    }
                };

                menu.Items.Add(setBgItem);

                menu.Items.Add(new Separator());
            }
            // --- В. ОБЩИЕ ПУНКТЫ (Слои и Удаление) ---
            // Доступны для ВСЕХ (и Линии, и Фигуры, и Текста)

            MenuItem layersItem = new MenuItem { Header = "Порядок слоев", Icon = CreateVectorIcon(Icons.Layers) };
            layersItem.Items.Add(CreateMenuItem("На передний план", Icons.ArrowUpFull, () => ChangeZIndex(element, ZOrderMode.ToFront)));
            layersItem.Items.Add(CreateMenuItem("Переместить выше", Icons.ArrowUp, () => ChangeZIndex(element, ZOrderMode.StepUp)));
            layersItem.Items.Add(CreateMenuItem("Переместить ниже", Icons.ArrowDown, () => ChangeZIndex(element, ZOrderMode.StepDown)));
            layersItem.Items.Add(CreateMenuItem("На задний план", Icons.ArrowDownFull, () => ChangeZIndex(element, ZOrderMode.ToBack)));
            menu.Items.Add(layersItem);

            menu.Items.Add(new Separator());

            MenuItem deleteItem = CreateMenuItem("Удалить", Icons.Close, () =>
            {
                bool isPartOfSelection = (_selectedElements != null && _selectedElements.Contains(element)) || _selectedElement == element;
                if (!isPartOfSelection)
                {
                    _selectedElement = element;
                    _selectedElements?.Clear();
                }
                DeleteSelectedElements();
            });
            deleteItem.Foreground = new SolidColorBrush(Color.FromRgb(255, 80, 80));
            menu.Items.Add(deleteItem);

            element.ContextMenu = menu;
        }
        private object CreateColorPaletteCompact(Action<SolidColorBrush> applyColor)
        {
            // 1. Список цветов.
            var colors = new[]
            {
                Brushes.Red, Brushes.OrangeRed, Brushes.Orange, Brushes.Yellow, Brushes.GreenYellow,
                Brushes.Green, Brushes.LightBlue, Brushes.Blue, Brushes.Purple, Brushes.Violet,
                Brushes.White, Brushes.LightGray, Brushes.Gray, Brushes.Black 
            };

            // Ширина
            WrapPanel panel = new WrapPanel { Width = 160 };

            // 2. Генерируем 14 кнопок цветов
            foreach (var color in colors)
            {
                Button btn = new Button
                {
                    Width = 24,
                    Height = 24,
                    Margin = new Thickness(2),
                    Background = color,
                    BorderBrush = new SolidColorBrush(Color.FromRgb(80, 80, 80)),
                    BorderThickness = new Thickness(1),
                    Cursor = System.Windows.Input.Cursors.Hand,
                    ToolTip = color.ToString()
                };

                // Скругление
                btn.Resources.Add(typeof(Border), new Style(typeof(Border))
                {
                    Setters = { new Setter(Border.CornerRadiusProperty, new CornerRadius(12)) }
                });

                btn.Click += (s, e) => applyColor(color);
                panel.Children.Add(btn);
            }

            // --- 3. КНОПКА "+" (15-й элемент) ---
            Button moreBtn = new Button
            {
                Width = 24,
                Height = 24,
                Margin = new Thickness(2),
                Background = new SolidColorBrush(Color.FromRgb(60, 60, 60)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(100, 100, 100)),
                BorderThickness = new Thickness(1),
                Cursor = System.Windows.Input.Cursors.Hand,
                ToolTip = "Другой цвет..."
            };

            moreBtn.Resources.Add(typeof(Border), new Style(typeof(Border))
            {
                Setters = { new Setter(Border.CornerRadiusProperty, new CornerRadius(12)) }
            });

            moreBtn.Content = new TextBlock
            {
                Text = "+",
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, -2, 0, 0)
            };

            moreBtn.Click += (s, e) =>
            {
                var popup = new PopupWindow(inkCanvas,null);
                popup.Owner = Window.GetWindow(inkCanvas);
                popup.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                popup.IsInkMode = false;
                popup.ColorChanged += (newColor) =>
                {
                    var brush = new SolidColorBrush(newColor);
                    applyColor(brush);
                };

                popup.Deactivated += (senderWindow, args) =>
                {
                    var p = (PopupWindow)senderWindow;
                    p.Close();
                };

                popup.Show();
            };

            panel.Children.Add(moreBtn);

            return new MenuItem { Header = panel, StaysOpenOnClick = true };
        }
        private object CreateSliderItem(double current, double min, double max, Action<double> onChange)
        {
            // 1. МЕНЯЕМ КОНТЕЙНЕР
            // Делаем его широким (180), а высоту ставим Auto
            Grid grid = new Grid
            {
                Width = 180,
                Margin = new Thickness(5)
            };

            // 2. МЕНЯЕМ СТРОКИ НА КОЛОНКИ
            // Слева (0) - слайдер (растягивается), Справа (1) - текст
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // 3. САМ СЛАЙДЕР
            Slider slider = new Slider
            {
                Orientation = Orientation.Horizontal,
                Minimum = min,
                Maximum = max,
                Value = current,
                TickFrequency = 1,
                IsSnapToTickEnabled = true,
                VerticalAlignment = VerticalAlignment.Center
            };

            // ВАЖНО: Тут нужно использовать ГОРИЗОНТАЛЬНЫЙ стиль
            // (Код стиля я дал ниже, его нужно добавить в XAML)
            if (Application.Current.MainWindow.Resources.Contains("ModernHorizontalSlider"))
            {
                slider.Style = (Style)Application.Current.MainWindow.Resources["ModernHorizontalSlider"];
            }

            // 4. ТЕКСТ (Справа)
            TextBlock valueText = new TextBlock
            {
                Text = current.ToString("0"),
                Width = 30,
                TextAlignment = TextAlignment.Right, // Прижат вправо
                VerticalAlignment = VerticalAlignment.Center, // По центру высоты
                Foreground = Brushes.Gray,
                FontSize = 11,
                Margin = new Thickness(5, 0, 0, 0) // Отступ слева от слайдера
            };

            // 5. ЛОГИКА
            slider.ValueChanged += (s, e) =>
            {
                onChange(slider.Value);
                valueText.Text = slider.Value.ToString("0");
            };

            // 6. РАЗМЕЩЕНИЕ (В КОЛОНКАХ, А НЕ СТРОКАХ)
            Grid.SetColumn(slider, 0);
            Grid.SetColumn(valueText, 1);

            grid.Children.Add(slider);
            grid.Children.Add(valueText);

            return new MenuItem { Header = grid, StaysOpenOnClick = true };
        }
        private MenuItem CreateMenuItem(string header, string iconData, Action action)
        {
            MenuItem item = new MenuItem { Header = header };
            if (!string.IsNullOrEmpty(iconData))
                item.Icon = CreateVectorIcon(iconData);

            item.Click += (s, e) => action();
            return item;
        }
        private Path CreateVectorIcon(string data)
        {
            return new Path
            {
                Data = Geometry.Parse(data),
                Fill = Brushes.LightGray,
                Width = 14,
                Height = 14,
                Stretch = Stretch.Uniform,
                VerticalAlignment = VerticalAlignment.Center
            };
        }
        private object CreateFontSelector(Action<FontFamily> applyFont)
        {
            // Список популярных шрифтов, которые есть почти на всех Windows
            string[] fonts = { "Arial", "Segoe UI", "Times New Roman", "Verdana", "Comic Sans MS", "Courier New", "Impact", "Georgia" };

            StackPanel panel = new StackPanel { Width = 150 };

            foreach (var fontName in fonts)
            {
                Button btn = new Button
                {
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Padding = new Thickness(5),
                    Cursor = Cursors.Hand,
                    Margin = new Thickness(1)
                };

                // Текст кнопки отображается этим же шрифтом, чтобы было видно превью
                btn.Content = new TextBlock
                {
                    Text = fontName,
                    FontFamily = new FontFamily(fontName),
                    FontSize = 14,
                    Foreground = Brushes.White
                };

                // Подсветка при наведении
                btn.Resources.Add(typeof(Border), new Style(typeof(Border))
                {
                    Setters = { new Setter(Border.CornerRadiusProperty, new CornerRadius(3)) }
                });

                // Логика нажатия
                btn.Click += (s, e) => applyFont(new FontFamily(fontName));

                panel.Children.Add(btn);
            }

            // Оборачиваем в ScrollViewer, если шрифтов будет много
            ScrollViewer scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 200, Content = panel };

            return new MenuItem { Header = scroll, StaysOpenOnClick = true };
        }
    }
}
