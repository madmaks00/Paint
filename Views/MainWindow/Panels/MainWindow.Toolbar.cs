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
using System.Windows.Documents;
using System.Windows.Data;
using System.Globalization;

namespace WpfApp4
{
    public partial class MainWindow
    {
        private void ToggleClear_Click(object sender, RoutedEventArgs e)
        {
            inkCanvas.EditingMode = InkCanvasEditingMode.EraseByPoint;
            inkCanvas.Cursor = Cursors.Cross;
            inkCanvas.EraserShape = new EllipseStylusShape(inkCanvas.DefaultDrawingAttributes.Width, inkCanvas.DefaultDrawingAttributes.Height);
        }
        private void Color_Click(object sender, RoutedEventArgs e)
        {
            var clickedButton = sender as Button;
            if (TargetButton.Background == clickedButton.Background)
                return;
            if (sender is Button btn)
            {
                // Меняем цвет пера InkCanvas
                inkCanvas.DefaultDrawingAttributes.Color = ((SolidColorBrush)btn.Background).Color;


                // например, меняем цвет другой кнопки (пусть у неё x:Name="TargetButton")
                TargetButton.Background = clickedButton.Background;
            }
            PlayAnim();
        }
        private void PlayAnim()
        {
            var button = (Button)TargetButton;
            if (button.RenderTransform == null || !(button.RenderTransform is ScaleTransform))
                button.RenderTransform = new ScaleTransform(1, 1);
            button.RenderTransformOrigin = new Point(0.5, 0.5);

            var scale = (ScaleTransform)button.RenderTransform;

            var grow = new DoubleAnimation(1, 1.05, TimeSpan.FromSeconds(0.05));
            grow.AutoReverse = true; // автоматически вернёт обратно
            grow.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut };

            scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
        }
        private void ToggleBrush_Click(object sender, RoutedEventArgs e)
        {
            inkCanvas.EditingMode = InkCanvasEditingMode.Ink;
            inkCanvas.Cursor = Cursors.Pen;
        }
        private void ToggleDrawing_Click(object sender, RoutedEventArgs e)
        {
            inkCanvas.EditingMode = InkCanvasEditingMode.None;
            inkCanvas.Cursor = Cursors.Arrow;
        }
        private void OpenDialogBtn_Click(object sender, RoutedEventArgs e)
        {
            var popup = new PopupWindow(inkCanvas, TargetButton);
            popup.Owner = this;
            popup.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            popup.Deactivated += (s, args) => popup.Close();

            popup.Show();
        }
        private void BrushSizeBtn_Click(object sender, RoutedEventArgs e)
        {
            BrushSizePopup.Placement = PlacementMode.Absolute;

            double popupHeight = 350;
            double windowHeight = this.ActualHeight;

            BrushSizePopup.HorizontalOffset = 10;
            BrushSizePopup.VerticalOffset = (windowHeight - popupHeight) / 2;

            BrushSizePopup.IsOpen = true;
        }
        private void BrushSizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (inkCanvas.EditingMode == InkCanvasEditingMode.Ink)
            {
                inkCanvas.DefaultDrawingAttributes.Width = e.NewValue;
                inkCanvas.DefaultDrawingAttributes.Height = e.NewValue;
            }
            else
            {
                inkCanvas.EraserShape = new EllipseStylusShape(e.NewValue, e.NewValue);
            }
        }
        private void AddUI_Click(object sender, RoutedEventArgs e)
        {
            var rb = sender as RadioButton;
            if (sender is FrameworkElement fe && fe.Tag is string shapeType)
            {
                if (_isAddingUI && rb == _activeToolButton)
                {
                    Mouse.OverrideCursor = null;
                    _activeToolButton.IsChecked = false;
                    _activeToolButton = null;
                    _isAddingUI = false;
                    _currentShapeType = null;
                    ToggleBrush_Click(sender, e);
                    toggleClearButton.IsChecked = true;
                    return;
                }

                _activeToolButton = rb;
                _isAddingUI = true;
                _currentShapeType = shapeType;

                SelectElement(null);
                inkCanvas.EditingMode = InkCanvasEditingMode.None;

                Mouse.OverrideCursor = Cursors.Cross;
                _activeToolButton = rb;
            }
        }
        private void BrushInkCanvas_Click(object sender, RoutedEventArgs e)
        {
            inkCanvas.Background = new SolidColorBrush(inkCanvas.DefaultDrawingAttributes.Color);
        }
        private void PolyLineBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_isPolyLineMode)
            {
                inkCanvas.EditingMode = InkCanvasEditingMode.None;
                inkCanvas.Cursor = Cursors.Arrow;
                ToggleDrawBtn.IsChecked = true;
            }
            else
            {
                inkCanvas.EditingMode = InkCanvasEditingMode.None;
                inkCanvas.Cursor = Cursors.Pen;
            }
            _isPolyLineMode = !_isPolyLineMode;
            SelectElement(null);
            SelectElements(null);
        }
        private void SetElementsState(bool isEnabled, params UIElement[] elements)
        {
            // Целевая прозрачность: если включено -> 1, если выключено -> 0.35
            double targetOpacity = isEnabled ? 1.0 : 0.35;

            // Настройка анимации
            var animation = new DoubleAnimation
            {
                To = targetOpacity,
                Duration = TimeSpan.FromSeconds(0.2), // Время анимации (0.2 секунды)
                FillBehavior = FillBehavior.HoldEnd   // Оставить значение после завершения
            };

            // Применяем настройки ко всем переданным элементам
            foreach (var element in elements)
            {
                element.IsEnabled = isEnabled; // Переключаем активность (клик) сразу
                element.BeginAnimation(UIElement.OpacityProperty, animation); // Запускаем анимацию
            }
        }
    }
}
