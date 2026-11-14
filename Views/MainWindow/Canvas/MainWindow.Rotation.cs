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
        private void AddRotationHandle(FrameworkElement target)
        {
            // 1. Очистка старой ручки
            if (_rotationHandle != null && inkCanvas.Children.Contains(_rotationHandle))
            {
                inkCanvas.Children.Remove(_rotationHandle);
                _rotationHandle = null;
            }

            double handleSize = 24;

            var rotContainer = new Grid
            {
                Width = handleSize,
                Height = handleSize,
                Cursor = Cursors.Hand,
                RenderTransformOrigin = new Point(0.5, 0.5)
            };

            var bg = new Ellipse
            {
                Fill = new SolidColorBrush(Colors.White),
                Stroke = new SolidColorBrush(Color.FromRgb(200, 200, 200)), 
                StrokeThickness = 1,
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = Colors.Black,
                    Direction = 270,
                    ShadowDepth = 1,  
                    BlurRadius = 4,  
                    Opacity = 0.3 
                }
            };
            rotContainer.Children.Add(bg);

            var icon = new TextBlock
            {
                Text = "\xE72C",
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                FontSize = 14,  
                FontWeight = FontWeights.Normal, 
                Foreground = Brushes.Black,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 1, 0, 0),
                IsHitTestVisible = false 
            };
            rotContainer.Children.Add(icon);

            inkCanvas.Children.Add(rotContainer);
            Panel.SetZIndex(rotContainer, Int32.MaxValue);

            // Сохраняем ТОЛЬКО в спец. переменную.
            _rotationHandle = rotContainer;

            PositionHandle(rotContainer, target, new Point(0.5, 1), offsetY: 30);

            rotContainer.MouseEnter += (s, e) =>
            {
                // Анимируем фон (bg - это первый ребенок)
                if (bg.Fill is SolidColorBrush brush && !brush.IsFrozen)
                {
                    var anim = new System.Windows.Media.Animation.ColorAnimation(Colors.DodgerBlue, TimeSpan.FromMilliseconds(200));
                    brush.BeginAnimation(SolidColorBrush.ColorProperty, anim);
                }
                // Меняем цвет стрелочки на белый
                icon.Foreground = Brushes.White;
            };

            rotContainer.MouseLeave += (s, e) =>
            {
                if (bg.Fill is SolidColorBrush brush && !brush.IsFrozen)
                {
                    var anim = new System.Windows.Media.Animation.ColorAnimation(Colors.White, TimeSpan.FromMilliseconds(200));
                    brush.BeginAnimation(SolidColorBrush.ColorProperty, anim);
                }
                icon.Foreground = Brushes.Black;
            };

            // === ОБРАБОТЧИКИ ВРАЩЕНИЯ ===
            // Вешаем события на rotContainer
            double startAngle = 0;

            rotContainer.PreviewMouseLeftButtonDown += (s, e) =>
            {
                var rt = GetOrCreateRotateTransform(target);
                startAngle = rt.Angle;
                rotContainer.CaptureMouse();
                e.Handled = true;
            };
            rotContainer.PreviewMouseMove += (s, e) =>
            {
                if (!rotContainer.IsMouseCaptured) return;

                Point cursor = e.GetPosition(inkCanvas);

                double left = InkCanvas.GetLeft(target);
                double top = InkCanvas.GetTop(target);
                if (double.IsNaN(left)) left = 0;
                if (double.IsNaN(top)) top = 0;

                double w = double.IsNaN(target.Width) || target.Width == 0 ? target.ActualWidth : target.Width;
                double h = double.IsNaN(target.Height) || target.Height == 0 ? target.ActualHeight : target.Height;

                // Центр объекта (с учетом того, что поворот идет вокруг 0.5, 0.5)
                Point center = new Point(left + w / 2, top + h / 2);

                // Считаем угол
                double angleRad = Math.Atan2(cursor.Y - center.Y, cursor.X - center.X);
                double angleDeg = angleRad * 180.0 / Math.PI;
                double desired = angleDeg - 90.0;

                // ---- SNAP ----
                if (isAngleSnapLine)
                {
                    const double snapStep = 45.0;
                    const double snapThreshold = 12.0;

                    double snapped = Math.Round(desired / snapStep) * snapStep;

                    if (Math.Abs(desired - snapped) <= snapThreshold)
                        desired = snapped;
                }

                var rotTf = GetOrCreateRotateTransform(target);
                rotTf.Angle = desired;

                if (_selectionBorder != null)
                {
                    var selRt = GetOrCreateRotateTransform(_selectionBorder);
                    selRt.Angle = desired;
                }


                // Обновляем 8 ручек изменения размера
                // Тут просто идем по _resizeHandles, не беспокоясь, что там есть ручка вращения
                Point[] positions =
                {
             new Point(0, 0),  new Point(0.5, 0),  new Point(1, 0),
             new Point(0, 0.5),                    new Point(1, 0.5),
             new Point(0, 1),  new Point(0.5, 1),  new Point(1, 1)
        };

                for (int i = 0; i < _resizeHandles.Count; i++)
                {
                    var hr = _resizeHandles[i];
                    if (!inkCanvas.Children.Contains(hr)) continue;
                    int idx = i;
                    if (idx < positions.Length)
                    {
                        PositionHandle(hr, target, positions[idx]);
                    }
                }

                // Позиционируем саму ручку вращения
                PositionHandle(rotContainer, target, new Point(0.5, 1), offsetY: 30);
                e.Handled = true;
            };

            rotContainer.PreviewMouseLeftButtonUp += (s, e) =>
            {
                if (rotContainer.IsMouseCaptured)
                {
                    rotContainer.ReleaseMouseCapture();

                    var rt = GetOrCreateRotateTransform(target);
                    double finalAngle = rt.Angle;

                    // 2. Создаем команду, используя startAngle, который мы запомнили в Down
                    // Проверка на > 0.001 нужна, чтобы не спамить историю, если вы просто кликнули без движения
                    if (Math.Abs(finalAngle - startAngle) > 0.001)
                    {
                        var cmd = new RotateElementCommand(target, _selectionBorder, startAngle, finalAngle);
                        _history.ExecuteCommand(cmd);
                    }
                }
                e.Handled = true;
            };
        }
        private void EnsureRotateTransformExistsOn(FrameworkElement border, RotateTransform sharedRotate)
        {
            border.RenderTransformOrigin = new Point(0.5, 0.5);

            if (border.RenderTransform is TransformGroup tg)
            {
                var existing = tg.Children.OfType<RotateTransform>().FirstOrDefault();
                if (existing != null)
                {
                    // заменим на ссылку на sharedRotate
                    int idx = tg.Children.IndexOf(existing);
                    tg.Children[idx] = sharedRotate;
                    return;
                }
                tg.Children.Add(sharedRotate);
                return;
            }

            // если просто пусто/не-группа
            var group = new TransformGroup();
            if (!(border.RenderTransform is MatrixTransform && ((MatrixTransform)border.RenderTransform).Matrix.IsIdentity))
                group.Children.Add(border.RenderTransform);
            group.Children.Add(sharedRotate);
            border.RenderTransform = group;
        }
        private RotateTransform GetOrCreateRotateTransform(FrameworkElement target)
        {
            if (target == null) return new RotateTransform(0);

            target.RenderTransformOrigin = new Point(0.5, 0.5);

            if (target.RenderTransform is RotateTransform rt)
                return rt;

            if (target.RenderTransform is TransformGroup tg)
            {
                var existing = tg.Children.OfType<RotateTransform>().FirstOrDefault();
                if (existing != null) return existing;
                var newRt = new RotateTransform(0);
                tg.Children.Add(newRt);
                return newRt;
            }

            // если есть другой transform — завернём в TransformGroup
            var group = new TransformGroup();
            if (!(target.RenderTransform is MatrixTransform && ((MatrixTransform)target.RenderTransform).Matrix.IsIdentity))
            {
                group.Children.Add(target.RenderTransform);
            }
            var rotate = new RotateTransform(0);
            group.Children.Add(rotate);
            target.RenderTransform = group;
            return rotate;
        }
    }
}
