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
        private void OnFlipHorizontalClicked(object sender, RoutedEventArgs e)
        {
            if (_selectedElement is Image image)
            {
                //image.RenderTransformOrigin = new Point(0.5, 0.5);

                if (image.RenderTransform is ScaleTransform scale)
                {
                    scale.ScaleX *= -1;
                }
                else
                {
                    image.RenderTransform = new ScaleTransform(-1, 1);
                }
            }

        }
        private void OnFlipVerticalClicked(object sender, RoutedEventArgs e)
        {
            if (_selectedElement is Image image)
            {
                //image.RenderTransformOrigin = new Point(0.5, 0.5);

                if (image.RenderTransform is ScaleTransform scale)
                {
                    scale.ScaleY *= -1;
                }
                else
                {
                    image.RenderTransform = new ScaleTransform(-1, 1);
                }
            }
        }
        private void ChangeSizeAndAngleObject_Click(object sender, RoutedEventArgs e)
        {
            if (!(_selectedElement is TextBox) && _selectedElement != null && !(_selectedElement is Line) && !(_selectedElement is Polyline))
            {
                LoadElementData();
                SettingsPopup.IsOpen = true;
            }
        }
        private void LoadElementData()
        {
            if (_selectedElement is FrameworkElement element)
            {
                // 1. Размеры
                double currentWidth = double.IsNaN(element.Width) ? element.ActualWidth : element.Width;
                double currentHeight = double.IsNaN(element.Height) ? element.ActualHeight : element.Height;

                WidthInput.Text = currentWidth.ToString("F0");
                HeightInput.Text = currentHeight.ToString("F0");

                // 2. Угол поворота
                double angle = 0;
                if (element.RenderTransform is RotateTransform rt)
                {
                    angle = rt.Angle;
                }
                else if (element.RenderTransform is TransformGroup group)
                {
                    var rotate = group.Children.OfType<RotateTransform>().FirstOrDefault();
                    if (rotate != null) angle = rotate.Angle;
                }
                AngleInput.Text = angle.ToString("F0");

                // 3. Радиус скругления (НОВАЯ ЧАСТЬ)
                if (element is Rectangle rect)
                {
                    // У прямоугольника берем RadiusX (считаем, что X и Y одинаковые)
                    RadiusInput.Text = rect.RadiusX.ToString("F0");
                    RadiusInput.IsEnabled = true; // Разрешаем редактирование
                }
                else if (element is Border border)
                {
                    // У Border берем TopLeft (считаем, что все углы одинаковые)
                    RadiusInput.Text = border.CornerRadius.TopLeft.ToString("F0");
                    RadiusInput.IsEnabled = true;
                }
                else
                {
                    // Для Ellipse, Line, Polyline, TextBox скругление неактуально
                    RadiusInput.Text = "0";
                    RadiusInput.IsEnabled = false; // Блокируем поле
                }
            }
        }
        private void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedElement is FrameworkElement element)
            {
                // 1. Сначала определяем ТЕКУЩИЙ угол поворота, чтобы не потерять его
                double currentAngle = 0;

                if (element.RenderTransform is RotateTransform existingRt)
                {
                    currentAngle = existingRt.Angle;
                }
                else if (element.RenderTransform is TransformGroup group)
                {
                    
                    var rotateChild = group.Children.OfType<RotateTransform>().FirstOrDefault();
                    if (rotateChild != null)
                    {
                        currentAngle = rotateChild.Angle;
                    }
                }

                // 2. Парсим значения. Если парсинг угла не удался — берем currentAngle
                if (!double.TryParse(WidthInput.Text, out double newWidth)) newWidth = element.ActualWidth;
                if (!double.TryParse(HeightInput.Text, out double newHeight)) newHeight = element.ActualHeight;

                // ВАЖНОЕ ИЗМЕНЕНИЕ: fallback не в 0, а в currentAngle
                if (!double.TryParse(AngleInput.Text.Replace("°", ""), out double newAngle))
                {
                    newAngle = currentAngle;
                }
                if (double.TryParse(RadiusInput.Text, out double radius))
                {
                    if (_selectedElement is Rectangle rect)
                    {
                        rect.RadiusX = radius;
                        rect.RadiusY = radius;
                    }
                    else if (_selectedElement is Border border)
                    {
                        border.CornerRadius = new CornerRadius(radius);
                    }
                }
                // 3. Применяем размеры
                element.Width = newWidth;
                element.Height = newHeight;

                // 4. Работаем с трансформацией
                element.RenderTransformOrigin = new Point(0.5, 0.5);

                if (element.RenderTransform is RotateTransform rt)
                {
                    rt.Angle = newAngle;
                }
                else if (element.RenderTransform is TransformGroup group)
                {
                    var rotate = group.Children.OfType<RotateTransform>().FirstOrDefault();
                    if (rotate != null)
                    {
                        rotate.Angle = newAngle;
                    }
                    else
                    {
                        group.Children.Add(new RotateTransform(newAngle));
                    }
                }
                else
                {
                    var newGroup = new TransformGroup();
                    if (element.RenderTransform != null && element.RenderTransform != Transform.Identity)
                    {
                        newGroup.Children.Add(element.RenderTransform);
                    }
                    newGroup.Children.Add(new RotateTransform(newAngle));
                    element.RenderTransform = newGroup;
                }
                UpdateLayout();
                SelectElement(_selectedElement);
                SettingsPopup.IsOpen = false;
            }
        }
        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            SettingsPopup.IsOpen = false;
        }
    }
}
