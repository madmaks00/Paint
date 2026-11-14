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
        private void UpdateLineHandlePositions(Line line, Ellipse startHandle, Ellipse endHandle)
        {
            GeneralTransform transform = line.TransformToAncestor(inkCanvas);

            Point start = transform.Transform(new Point(line.X1, line.Y1));
            Point end = transform.Transform(new Point(line.X2, line.Y2));

            InkCanvas.SetLeft(startHandle, start.X - startHandle.Width / 2);
            InkCanvas.SetTop(startHandle, start.Y - startHandle.Height / 2);

            InkCanvas.SetLeft(endHandle, end.X - endHandle.Width / 2);
            InkCanvas.SetTop(endHandle, end.Y - endHandle.Height / 2);

            Panel.SetZIndex(startHandle, Int32.MaxValue);
            Panel.SetZIndex(endHandle, Int32.MaxValue);
        }
        private void AddLineHandles(Line line)
        {
            // Удаляем старые ручки
            foreach (var handle in _resizeHandles)
                inkCanvas.Children.Remove(handle);
            _resizeHandles.Clear();

            // Создаём ручки (стили как у тебя)
            var borderBrush = new SolidColorBrush(Color.FromRgb(200, 200, 200));
            var shadowEffect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = Colors.Black,
                Direction = 270,
                ShadowDepth = 1,
                BlurRadius = 4,
                Opacity = 0.3
            };

            Ellipse startHandle = new Ellipse
            {
                Width = 12,
                Height = 12,
                Fill = Brushes.White,
                Stroke = borderBrush,
                StrokeThickness = 1,
                Cursor = Cursors.SizeAll,
                Effect = shadowEffect
            };

            Ellipse endHandle = new Ellipse
            {
                Width = 12,
                Height = 12,
                Fill = Brushes.White,
                Stroke = borderBrush,
                StrokeThickness = 1,
                Cursor = Cursors.SizeAll,
                Effect = shadowEffect
            };

            inkCanvas.Children.Add(startHandle);
            inkCanvas.Children.Add(endHandle);

            UpdateLineHandlePositions(line, startHandle, endHandle);
            UpdateLayout();
            _resizeHandles.Add(startHandle);
            _resizeHandles.Add(endHandle);

            // --- ПЕРЕМЕННЫЕ СОСТОЯНИЯ ---
            double initX1 = 0, initY1 = 0, initX2 = 0, initY2 = 0;
            double initLeft = 0, initTop = 0;

            // 🔥 НОВАЯ ПЕРЕМЕННАЯ: Глобальная точка "якоря" (той стороны, которую НЕ трогаем)
            Point fixedPointGlobal = new Point(0, 0);

            // ============================================
            // ---------- НАЧАЛО ЛИНИИ (Start) ------------
            // ============================================
            startHandle.PreviewMouseLeftButtonDown += (s, e) =>
            {
                startHandle.CaptureMouse();
                startHandle.Tag = e.GetPosition(inkCanvas);

                // 1. Сохраняем Undo данные
                initLeft = InkCanvas.GetLeft(line);
                initTop = InkCanvas.GetTop(line);
                if (double.IsNaN(initLeft)) initLeft = 0;
                if (double.IsNaN(initTop)) initTop = 0;

                initX1 = line.X1; initY1 = line.Y1;
                initX2 = line.X2; initY2 = line.Y2;

                // 🔥 2. ЗАПОМИНАЕМ ГЛОБАЛЬНУЮ ПОЗИЦИЮ КОНЦА (Якорь)
                // Вычисляем один раз сейчас и больше не трогаем, пока не отпустим мышь
                fixedPointGlobal = line.TranslatePoint(new Point(line.X2, line.Y2), inkCanvas);

                e.Handled = true;
            };

            startHandle.MouseMove += (s, e) =>
            {
                if (!startHandle.IsMouseCaptured)
                    return;

                // 1. Считаем глобальные координаты
                Point currentGlobal = e.GetPosition(inkCanvas);
                Point finalStartGlobal = currentGlobal;

                // 2. Применяем Snap (если нужно)
                if (isAngleSnapLine)
                {
                    double vx = currentGlobal.X - fixedPointGlobal.X;
                    double vy = currentGlobal.Y - fixedPointGlobal.Y;

                    double angleRad = Math.Atan2(vy, vx);
                    double angleDeg = angleRad * 180 / Math.PI;

                    double step = 45.0;
                    double tolerance = 15.0;
                    double snapped = Math.Round(angleDeg / step) * step;
                    double delta = Math.Abs(angleDeg - snapped);
                    if (delta > 180) delta = 360 - delta;
                    double finalDeg = delta <= tolerance ? snapped : angleDeg;
                    double finalRad = finalDeg * Math.PI / 180;
                    double length = Math.Sqrt(vx * vx + vy * vy);

                    finalStartGlobal = new Point(
                        fixedPointGlobal.X + Math.Cos(finalRad) * length,
                        fixedPointGlobal.Y + Math.Sin(finalRad) * length);
                }

                // 3. Обновляем саму линию (двигаем Left/Top и X/Y)
                UpdateLineFromGlobalPoints(line, finalStartGlobal, fixedPointGlobal);

                // 4. 🔥 ФИКС ДРОЖАНИЯ: Ставим ручки прямо по известным координатам
                // Не читаем InkCanvas.GetLeft(line), ставим напрямую!

                // Ручка, которую тащим (Start)
                double r = startHandle.Width / 2;
                InkCanvas.SetLeft(startHandle, finalStartGlobal.X - r);
                InkCanvas.SetTop(startHandle, finalStartGlobal.Y - r);

                // Ручка, которая стоит на месте (End)
                // Используем fixedPointGlobal, который мы запомнили при клике. Он 100% не дрожит.
                InkCanvas.SetLeft(endHandle, fixedPointGlobal.X - r);
                InkCanvas.SetTop(endHandle, fixedPointGlobal.Y - r);

                e.Handled = true;
            };

            startHandle.MouseLeftButtonUp += (s, e) =>
            {
                if (!startHandle.IsMouseCaptured) return;
                startHandle.ReleaseMouseCapture();

                double finalLeft = InkCanvas.GetLeft(line);
                double finalTop = InkCanvas.GetTop(line);
                if (double.IsNaN(finalLeft)) finalLeft = 0;
                if (double.IsNaN(finalTop)) finalTop = 0;

                bool changed = Math.Abs(line.X1 - initX1) > 0.1 || Math.Abs(line.Y1 - initY1) > 0.1 ||
                               Math.Abs(finalLeft - initLeft) > 0.1 || Math.Abs(finalTop - initTop) > 0.1;

                if (changed)
                {
                    var cmd = new EditLineCommand(line,
                        initLeft, initTop, initX1, initY1, initX2, initY2,
                        finalLeft, finalTop, line.X1, line.Y1, line.X2, line.Y2);
                    _history.ExecuteCommand(cmd);
                }
                e.Handled = true;
            };


            // ============================================
            // ---------- КОНЕЦ ЛИНИИ (End) ---------------
            // ============================================
            endHandle.PreviewMouseLeftButtonDown += (s, e) =>
            {
                endHandle.CaptureMouse();
                endHandle.Tag = e.GetPosition(inkCanvas);

                initLeft = InkCanvas.GetLeft(line);
                initTop = InkCanvas.GetTop(line);
                if (double.IsNaN(initLeft)) initLeft = 0;
                if (double.IsNaN(initTop)) initTop = 0;

                initX1 = line.X1; initY1 = line.Y1;
                initX2 = line.X2; initY2 = line.Y2;

                // 🔥 2. ЗАПОМИНАЕМ ГЛОБАЛЬНУЮ ПОЗИЦИЮ НАЧАЛА (Якорь)
                fixedPointGlobal = line.TranslatePoint(new Point(line.X1, line.Y1), inkCanvas);

                e.Handled = true;
            };

            endHandle.MouseMove += (s, e) =>
            {
                if (!endHandle.IsMouseCaptured)
                    return;

                // 1. Считаем глобальные координаты
                Point currentGlobal = e.GetPosition(inkCanvas);
                Point finalEndGlobal = currentGlobal;

                // 2. Snap
                if (isAngleSnapLine)
                {
                    double vx = currentGlobal.X - fixedPointGlobal.X;
                    double vy = currentGlobal.Y - fixedPointGlobal.Y;

                    double angleRad = Math.Atan2(vy, vx);
                    double angleDeg = angleRad * 180 / Math.PI;

                    double step = 45.0;
                    double tolerance = 15.0;
                    double snapped = Math.Round(angleDeg / step) * step;
                    double delta = Math.Abs(angleDeg - snapped);
                    if (delta > 180) delta = 360 - delta;
                    double finalDeg = delta <= tolerance ? snapped : angleDeg;
                    double finalRad = finalDeg * Math.PI / 180;
                    double length = Math.Sqrt(vx * vx + vy * vy);

                    finalEndGlobal = new Point(
                        fixedPointGlobal.X + Math.Cos(finalRad) * length,
                        fixedPointGlobal.Y + Math.Sin(finalRad) * length);
                }

                // 3. Обновляем линию
                UpdateLineFromGlobalPoints(line, fixedPointGlobal, finalEndGlobal);

                // 4. 🔥 ФИКС ДРОЖАНИЯ
                double r = endHandle.Width / 2;

                // Ручка, которая стоит на месте (Start)
                InkCanvas.SetLeft(startHandle, fixedPointGlobal.X - r);
                InkCanvas.SetTop(startHandle, fixedPointGlobal.Y - r);

                // Ручка, которую тащим (End)
                InkCanvas.SetLeft(endHandle, finalEndGlobal.X - r);
                InkCanvas.SetTop(endHandle, finalEndGlobal.Y - r);

                e.Handled = true;
            };

            endHandle.MouseLeftButtonUp += (s, e) =>
            {
                if (!endHandle.IsMouseCaptured) return;
                endHandle.ReleaseMouseCapture();

                double finalLeft = InkCanvas.GetLeft(line);
                double finalTop = InkCanvas.GetTop(line);
                if (double.IsNaN(finalLeft)) finalLeft = 0;
                if (double.IsNaN(finalTop)) finalTop = 0;

                bool changed = Math.Abs(line.X2 - initX2) > 0.1 || Math.Abs(line.Y2 - initY2) > 0.1 ||
                               Math.Abs(finalLeft - initLeft) > 0.1 || Math.Abs(finalTop - initTop) > 0.1;

                if (changed)
                {
                    var cmd = new EditLineCommand(line,
                        initLeft, initTop, initX1, initY1, initX2, initY2,
                        finalLeft, finalTop, line.X1, line.Y1, line.X2, line.Y2);
                    _history.ExecuteCommand(cmd);
                }
                e.Handled = true;
            };
        }
        // Вспомогательный метод для обновления линии по глобальным координатам
        private void UpdateLineFromGlobalPoints(Line line, Point globalStart, Point globalEnd)
        {
            // 1. Вычисляем новый bounding box (левый верхний угол)
            double newLeft = Math.Min(globalStart.X, globalEnd.X);
            double newTop = Math.Min(globalStart.Y, globalEnd.Y);

            // 2. Двигаем сам контрол Line
            InkCanvas.SetLeft(line, newLeft);
            InkCanvas.SetTop(line, newTop);

            // 3. Пересчитываем внутренние координаты (делаем их относительными и положительными)
            line.X1 = globalStart.X - newLeft;
            line.Y1 = globalStart.Y - newTop;
            line.X2 = globalEnd.X - newLeft;
            line.Y2 = globalEnd.Y - newTop;
        }
    }
}
