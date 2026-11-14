using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Reflection;

namespace WpfApp4
{
    public partial class MainWindow
    {
        private void LoadField(string path)
        {
            currentField = path;
            if (File.Exists(path))
            {
                using FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read);
                inkCanvas.Strokes = new StrokeCollection(fs);
            }

            else inkCanvas.Strokes.Clear();
        }
        private void SaveCurrentField()
        {
            if (!string.IsNullOrEmpty(currentField)) WriteStrokes(currentField, inkCanvas.Strokes);
        }
        private void SaveCanvasObjects(string path)
        {
            WriteCanvasObjects(path, CaptureCanvasObjects());
        }

        private List<CanvasObjectData> CaptureCanvasObjects()
        {
            var list = new List<CanvasObjectData>();
            // 1. СОХРАНЕНИЕ ФОНА (КАК ПЕРВЫЙ ЭЛЕМЕНТ)
            var backgroundData = new CanvasObjectData
            {
                Type = "CanvasBackground", // Специальный тип-маркер
                ZIndex = -999 // На всякий случай
            };

            if (inkCanvas.Background is SolidColorBrush solidBrush)
            {
                // Сохраняем цвет в поле FillColor
                backgroundData.FillColor = solidBrush.Color.ToString();
                list.Add(backgroundData);
            }
            else if (inkCanvas.Background is ImageBrush imgBrush && imgBrush.ImageSource is BitmapSource bmp)
            {
                backgroundData.Bitmap = SnapshotBitmap(bmp);
                list.Add(backgroundData);
            }
            else
            {
                // Если фон null или дефолтный, можно ничего не добавлять 
                // или добавить маркер для сброса фона при загрузке
                backgroundData.FillColor = "Transparent";
                list.Add(backgroundData);
            }

            foreach (var childObj in inkCanvas.Children)
            {
                // пропускаем служебные элементы (рамка/ручки/ручка поворота)
                if (childObj == _selectionBorder) continue;
                if (_resizeHandles.Contains(childObj)) continue;
                if (childObj == _rotationHandle) continue;
                if (childObj is FrameworkElement child)
                {
                    double left = InkCanvas.GetLeft(child);
                    double top = InkCanvas.GetTop(child);
                    if (double.IsNaN(left)) left = 0;
                    if (double.IsNaN(top)) top = 0;

                    double width = double.IsNaN(child.Width) || child.Width == 0 ? child.ActualWidth : child.Width;
                    double height = double.IsNaN(child.Height) || child.Height == 0 ? child.ActualHeight : child.Height;

                    // вычисляем угол поворота (если есть)
                    double rotation = 0;
                    if (child.RenderTransform is RotateTransform rt)
                        rotation = rt.Angle;
                    else if (child.RenderTransform is TransformGroup tg)
                    {
                        var r = tg.Children.OfType<RotateTransform>().FirstOrDefault();
                        if (r != null) rotation = r.Angle;
                    }

                    if (child is Image img && img.Source is BitmapSource bmp)
                    {
                        // --- ДОБАВЛЕНА ЭТА СТРОКА ---
                        int zIndex = Panel.GetZIndex(img);
                        // ----------------------------

                        list.Add(new CanvasObjectData
                        {
                            Type = "Image",
                            Left = left,
                            Top = top,
                            Width = width,
                            Height = height,
                            Bitmap = SnapshotBitmap(bmp),
                            Rotation = rotation,

                            // --- И ЭТА СТРОКА ---
                            ZIndex = zIndex
                            // --------------------
                        });
                    }
                    else if (child is Rectangle rect)
                    {
                        int zIndex = Panel.GetZIndex(rect);
                        var fill = rect.Fill as SolidColorBrush;
                        list.Add(new CanvasObjectData
                        {
                            Type = "Rectangle",
                            Left = left,
                            Top = top,
                            Width = width,
                            Height = height,
                            FillColor = fill?.Color.ToString(),
                            StrokeColor = (rect.Stroke as SolidColorBrush)?.Color.ToString(),
                            StrokeThickness = rect.StrokeThickness,
                            Rotation = rotation,
                            ZIndex = zIndex,
                            CornerRadius = rect.RadiusX
                        });
                    }
                    else if (child is Ellipse ellipse)
                    {
                        int zIndex = Panel.GetZIndex(ellipse);
                        var fill = ellipse.Fill as SolidColorBrush;
                        list.Add(new CanvasObjectData
                        {
                            Type = "Ellipse",
                            Left = left,
                            Top = top,
                            Width = width,
                            Height = height,
                            FillColor = fill?.Color.ToString(),
                            StrokeColor = (ellipse.Stroke as SolidColorBrush)?.Color.ToString(),
                            StrokeThickness = ellipse.StrokeThickness,
                            Rotation = rotation,
                            ZIndex = zIndex
                        });
                    }
                    else if (child is Line line)
                    {
                        int zIndex = Panel.GetZIndex(line);
                        list.Add(new CanvasObjectData
                        {
                            Type = "Line",
                            Left = left,
                            Top = top,
                            X1 = line.X1,
                            Y1 = line.Y1,
                            X2 = line.X2,
                            Y2 = line.Y2,
                            StrokeColor = (line.Stroke as SolidColorBrush)?.Color.ToString(),
                            StrokeThickness = line.StrokeThickness,
                            Rotation = rotation,
                            ZIndex = zIndex
                        });
                    }
                    else if (child is TextBox tb)
                    {
                        int zIndex = Panel.GetZIndex(tb);
                        list.Add(new CanvasObjectData
                        {
                            Type = "TextBox",
                            Left = left,
                            Top = top,
                            Width = tb.ActualWidth,
                            Text = tb.Text,
                            FontFamily = tb.FontFamily?.Source,
                            FontSize = tb.FontSize,
                            FontWeight = tb.FontWeight.ToString(),
                            FontStyle = tb.FontStyle.ToString(),
                            FontStretch = tb.FontStretch.ToString(),
                            ForegroundColor = (tb.Foreground as SolidColorBrush)?.Color.ToString(),
                            BackgroundColor = (tb.Background as SolidColorBrush)?.Color.ToString(),
                            TextAlignment = tb.TextAlignment,
                            HorizontalContentAlignment = tb.HorizontalContentAlignment,
                            VerticalContentAlignment = tb.VerticalContentAlignment,
                            TextWrapping = tb.TextWrapping == TextWrapping.Wrap,
                            AcceptsReturn = tb.AcceptsReturn,
                            Rotation = rotation,
                            ZIndex = zIndex
                        });
                    }
                    else if (child is Polygon poly)
                    {
                        var fill = poly.Fill as SolidColorBrush;
                        var stroke = poly.Stroke as SolidColorBrush;
                        int zIndex = Panel.GetZIndex(poly);
                        list.Add(new CanvasObjectData
                        {
                            Type = "Triangle", // Записываем тип как Triangle
                            Left = left,       // Координаты (GetLeft)
                            Top = top,         // Координаты (GetTop)
                            Width = width,     // Ширина элемента (ActualWidth или Width)
                            Height = height,   // Высота элемента
                            FillColor = fill?.Color.ToString(),
                            StrokeColor = stroke?.Color.ToString(),
                            StrokeThickness = poly.StrokeThickness,
                            Rotation = rotation, 
                            ZIndex = zIndex
                        });
                    }
                    else if (child is Polyline polyline)
                    {
                        int zIndex = Panel.GetZIndex(polyline);

                        // 1. Надежная сериализация точек (всегда через точку, разделитель - пробел)
                        var sb = new System.Text.StringBuilder();
                        foreach (var p in polyline.Points)
                        {
                            sb.Append(p.X.ToString(System.Globalization.CultureInfo.InvariantCulture));
                            sb.Append(",");
                            sb.Append(p.Y.ToString(System.Globalization.CultureInfo.InvariantCulture));
                            sb.Append(" "); // Пробел между точками
                        }
                        string pointsStr = sb.ToString().Trim();

                        // 2. Определяем реальные размеры для сохранения
                        // Если Width не задан (NaN), берем ActualWidth
                        double saveWidth = double.IsNaN(polyline.Width) ? polyline.ActualWidth : polyline.Width;
                        double saveHeight = double.IsNaN(polyline.Height) ? polyline.ActualHeight : polyline.Height;

                        list.Add(new CanvasObjectData
                        {
                            Type = "Polyline",
                            Left = left,
                            Top = top,
                            Width = saveWidth,
                            Height = saveHeight,
                            Points = pointsStr,
                            StrokeColor = (polyline.Stroke as SolidColorBrush)?.Color.ToString(),
                            FillColor = (polyline.Fill as SolidColorBrush)?.Color.ToString(),
                            StrokeThickness = polyline.StrokeThickness,
                            Rotation = rotation,
                            ZIndex = zIndex
                        });
                    }
                }
            }

            return list;
        }
        private void LoadCanvasObjects(string path)
        {
            if (File.Exists(path)) ApplyCanvasObjects(ReadCanvasObjects(path));
        }

        private void ApplyCanvasObjects(List<CanvasObjectData> list)
        {

            // удаляем старые визуальные объекты (кроме служебных)
            var toRemove = inkCanvas.Children.OfType<FrameworkElement>()
                .Where(ch => ch != _selectionBorder && !_resizeHandles.Contains(ch) && ch != _rotationHandle)
                .ToList();
            foreach (var r in toRemove) inkCanvas.Children.Remove(r);

            foreach (var obj in list)
            {
                if (obj.Type == "CanvasBackground")
                {
                    // Вариант 1: Это картинка
                    if (!string.IsNullOrEmpty(obj.ImageBase64))
                    {
                        try
                        {
                            var bitmap = obj.Bitmap ?? DecodeBitmap(obj.ImageBase64);

                            var imageBrush = new ImageBrush(bitmap);
                            imageBrush.Stretch = Stretch.UniformToFill;
                            inkCanvas.Background = imageBrush;
                        }
                        catch { inkCanvas.Background = Brushes.White; }
                    }
                    // Вариант 2: Это цвет
                    else if (!string.IsNullOrEmpty(obj.FillColor))
                    {
                        try
                        {
                            // Если сохранили "Transparent" или валидный цвет
                            inkCanvas.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(obj.FillColor));
                        }
                        catch
                        {
                            inkCanvas.Background = Brushes.White;
                        }
                    }

                    // Это не ребенок Canvas, идем дальше
                    continue;
                }
                FrameworkElement el = null;

                switch (obj.Type)
                {

                    case "Image":
                        if (!string.IsNullOrEmpty(obj.ImageBase64))
                        {
                            var bitmap = obj.Bitmap ?? DecodeBitmap(obj.ImageBase64);

                            var img = new Image
                            {
                                Source = bitmap,
                                Width = obj.Width,
                                Height = obj.Height,
                                Stretch = Stretch.Fill,
                                Cursor = Cursors.SizeAll,
                                IsHitTestVisible = true
                            };
                            el = img;
                        }
                        break;

                    case "Rectangle":
                        var rect = new Rectangle
                        {
                            Width = obj.Width,
                            Height = obj.Height,
                            Stroke = Brushes.Black,
                            StrokeThickness = obj.StrokeThickness,
                            Cursor = Cursors.SizeAll,
                            RadiusX = obj.CornerRadius,
                            RadiusY = obj.CornerRadius
                        };
                        if (!string.IsNullOrEmpty(obj.FillColor))
                        {
                            try { rect.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(obj.FillColor)); } catch { }
                        }
                        if (!string.IsNullOrEmpty(obj.StrokeColor))
                        {
                            try { rect.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString(obj.StrokeColor)); } catch { }
                        }
                        el = rect;

                        break;
                    case "Triangle":
                        // Создаем полигон с точками, образующими треугольник
                        var triangle = new Polygon
                        {
                            Points = new PointCollection
        {
            new Point(0.5, 0), // Вершина
            new Point(1, 1),   // Правый нижний угол
            new Point(0, 1)    // Левый нижний угол
        },
                            Stretch = Stretch.Fill, // Важно: чтобы он растягивался по Width/Height
                            Width = obj.Width,
                            Height = obj.Height,
                            StrokeThickness = obj.StrokeThickness,
                            Cursor = Cursors.SizeAll
                        };

                        // Восстанавливаем цвета
                        if (!string.IsNullOrEmpty(obj.FillColor))
                        {
                            try
                            {
                                triangle.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(obj.FillColor));
                            }
                            catch { }
                        }

                        if (!string.IsNullOrEmpty(obj.StrokeColor))
                        {
                            try
                            {
                                triangle.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString(obj.StrokeColor));
                            }
                            catch { }
                        }

                        // Если по умолчанию цвета нет, можно задать черный контур (как в твоем примере с Rectangle)
                        if (triangle.Stroke == null)
                        {
                            triangle.Stroke = Brushes.Black;
                        }

                        el = triangle;
                        break;
                    case "Ellipse":
                        var ellipse = new Ellipse
                        {
                            Width = obj.Width,
                            Height = obj.Height,
                            Stroke = Brushes.Black,
                            StrokeThickness = obj.StrokeThickness,
                            Cursor = Cursors.SizeAll
                        };
                        if (!string.IsNullOrEmpty(obj.FillColor))
                        {
                            try { ellipse.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(obj.FillColor)); } catch { }
                        }
                        if (!string.IsNullOrEmpty(obj.StrokeColor))
                        {
                            try { ellipse.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString(obj.StrokeColor)); } catch { }
                        }
                        el = ellipse;
                        break;

                    case "Line":
                        {
                            var line = new Line
                            {
                                X1 = obj.X1,
                                Y1 = obj.Y1,
                                X2 = obj.X2,
                                Y2 = obj.Y2,
                                Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString(obj.StrokeColor)),
                                StrokeThickness = obj.StrokeThickness,
                                StrokeStartLineCap = PenLineCap.Round,
                                StrokeEndLineCap = PenLineCap.Round
                            };

                            // Удаляем прямое добавление и MakeElementDraggable отсюда,
                            // так как это делается в конце метода для переменной el
                            // inkCanvas.Children.Add(line); <--- УДАЛИТЬ
                            // MakeElementDraggable(line);   <--- УДАЛИТЬ

                            el = line; // Присваиваем el, чтобы общий код внизу сработал (в т.ч. ZIndex)
                            break;
                        }
                    case "TextBox":
                        {
                            var tb = new TextBox
                            {
                                Text = obj.Text ?? "",
                                MinWidth = obj.Width,

                                FontFamily = !string.IsNullOrEmpty(obj.FontFamily)
                                    ? new FontFamily(obj.FontFamily)
                                    : SystemFonts.MessageFontFamily,

                                FontSize = obj.FontSize > 0 ? obj.FontSize : 14,

                                FontWeight = (FontWeight)new FontWeightConverter().ConvertFromString(obj.FontWeight ?? "Normal"),
                                FontStyle = (FontStyle)new FontStyleConverter().ConvertFromString(obj.FontStyle ?? "Normal"),
                                FontStretch = (FontStretch)new FontStretchConverter().ConvertFromString(obj.FontStretch ?? "Normal"),

                                Foreground = !string.IsNullOrEmpty(obj.ForegroundColor)
                                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(obj.ForegroundColor))
                                    : Brushes.Black,

                                Background = !string.IsNullOrEmpty(obj.BackgroundColor)
                                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(obj.BackgroundColor))
                                    : Brushes.Transparent,

                                TextAlignment = obj.TextAlignment,
                                HorizontalContentAlignment = obj.HorizontalContentAlignment,
                                VerticalContentAlignment = obj.VerticalContentAlignment,

                                TextWrapping = TextWrapping.Wrap,
                                AcceptsReturn = obj.AcceptsReturn,
                                AcceptsTab = true,

                                BorderThickness = new Thickness(0),
                                IsHitTestVisible = true,
                                CaretBrush = Brushes.Black,

                                // === ИСПРАВЛЕНИЕ 1: НАЧАЛЬНОЕ СОСТОЯНИЕ ===
                                // При загрузке запрещаем редактирование и фокус,
                                // чтобы объект можно было двигать.
                                IsReadOnly = true,
                                Focusable = false,
                                Cursor = Cursors.SizeAll
                            };

                            // === ИСПРАВЛЕНИЕ 2: ДОБАВЛЯЕМ ЛОГИКУ ПОВЕДЕНИЯ ===

                            // 1. Двойной клик -> Включаем редактирование
                            tb.PreviewMouseDoubleClick += (s, args) =>
                            {
                                tb.IsReadOnly = false;
                                tb.Focusable = true;
                                tb.Cursor = Cursors.IBeam;

                                tb.Focus();

                                // Умная установка курсора (туда, где кликнули)
                                Point mousePoint = args.GetPosition(tb);
                                int charIndex = tb.GetCharacterIndexFromPoint(mousePoint, true);

                                if (charIndex >= 0) tb.Select(charIndex, 0);
                                else tb.Select(tb.Text.Length, 0);

                                args.Handled = true;
                            };

                            // 2. Потеря фокуса -> Выключаем редактирование
                            tb.LostFocus += (s, args) =>
                            {
                                tb.IsReadOnly = true;
                                tb.Focusable = false;
                                tb.Cursor = Cursors.SizeAll;
                                tb.SelectionLength = 0;
                            };

                            // 3. Обновление ручек (чтобы они двигались вместе с изменением размера текста)
                            tb.SizeChanged += (sender, args) =>
                            {
                                // Проверка на null нужна, так как при загрузке ручки могут быть еще не инициализированы
                                if (_rotationHandle != null)
                                {
                                    PositionHandle((FrameworkElement)_rotationHandle, tb, new Point(0.5, 1), offsetY: 30);
                                }
                            };
                            el = tb;
                            break;
                        }
                    case "Polyline":
                        // 1. Надежный парсинг точек вручную
                        var points = new PointCollection();
                        if (!string.IsNullOrEmpty(obj.Points))
                        {
                            // Разбиваем строку по пробелам (каждый элемент - это "X,Y")
                            var rawPoints = obj.Points.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                            foreach (var rawPoint in rawPoints)
                            {
                                // Разбиваем "X,Y" по запятой или точке с запятой (на всякий случай)
                                var coords = rawPoint.Split(new[] { ',', ';' });
                                if (coords.Length == 2)
                                {
                                    if (double.TryParse(coords[0], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double x) &&
                                        double.TryParse(coords[1], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double y))
                                    {
                                        points.Add(new Point(x, y));
                                    }
                                }
                            }
                        }

                        var polyline = new Polyline
                        {
                            Points = points,

                            // Stretch.Fill обязателен, чтобы ручки изменения размера работали корректно.
                            // Он растягивает точки Points под размеры Width/Height.
                            Stretch = Stretch.Fill,

                            Width = obj.Width,
                            Height = obj.Height,

                            StrokeThickness = obj.StrokeThickness,
                            StrokeStartLineCap = PenLineCap.Round,
                            StrokeEndLineCap = PenLineCap.Round,
                            StrokeLineJoin = PenLineJoin.Round,
                            Cursor = Cursors.SizeAll
                        };

                        // Восстанавливаем цвет
                        if (!string.IsNullOrEmpty(obj.StrokeColor))
                        {
                            try { polyline.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString(obj.StrokeColor)); }
                            catch { polyline.Stroke = Brushes.Black; }
                        }
                        else
                        {
                            polyline.Stroke = Brushes.Black;
                        }
                        // Восстанавливаем заливку
                        if (!string.IsNullOrEmpty(obj.FillColor))
                        {
                            try
                            {
                                polyline.Fill = new SolidColorBrush(
                                    (Color)ColorConverter.ConvertFromString(obj.FillColor));
                            }
                            catch
                            {
                                polyline.Fill = null; // или Brushes.Transparent
                            }
                        }
                        else
                        {
                            polyline.Fill = null;
                        }

                        el = polyline;
                        break;
                    default:
                        // неизвестный тип — пропускаем
                        break;
                }

                if (el == null) continue;

                // позиция и размеры
                InkCanvas.SetLeft(el, Math.Max(0, obj.Left));
                InkCanvas.SetTop(el, Math.Max(0, obj.Top));

                if (obj.Width > 0 && el is not TextBox tb2) el.Width = obj.Width;
                if (obj.Height > 0 && el is not TextBox tb1) el.Height = obj.Height;

                // восстановим поворот (если есть)
                if (Math.Abs(obj.Rotation) > 0.0001)
                {
                    el.RenderTransformOrigin = new Point(0.5, 0.5);

                    if (el.RenderTransform is TransformGroup tg)
                    {
                        var existing = tg.Children.OfType<RotateTransform>().FirstOrDefault();
                        if (existing != null)
                            existing.Angle = obj.Rotation;
                        else
                            tg.Children.Add(new RotateTransform(obj.Rotation));
                    }
                    else
                    {
                        var group = new TransformGroup();
                        if (el.RenderTransform != null && !(el.RenderTransform is MatrixTransform m && m.Matrix.IsIdentity))
                            group.Children.Add(el.RenderTransform);
                        group.Children.Add(new RotateTransform(obj.Rotation));
                        el.RenderTransform = group;
                    }
                }

                // добавляем на холст и навешиваем обработчики
                inkCanvas.Children.Add(el);

                MakeElementDraggable(el);
                AttachContextMenu(el);
                Panel.SetZIndex(el, obj.ZIndex);
                if(maxZIndex < obj.ZIndex)
                {
                    maxZIndex = obj.ZIndex;
                }
                else if(minZIndex > obj.ZIndex) {
                    minZIndex = obj.ZIndex;
                }
            }
        }
    }
}
