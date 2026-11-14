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
        private void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                ScrollViewer scrollViewer = sender as ScrollViewer;

                Point mousePos = e.GetPosition(zoomBox);
                Point mouseView = e.GetPosition(scrollViewer);

                if (e.Delta > 0) zoom += 0.08;
                else zoom -= 0.08;

                zoom = Math.Clamp(zoom, 0.08, 5.0);

                zoomBox.LayoutTransform = new ScaleTransform(zoom, zoom);

                scrollViewer.ScrollToHorizontalOffset(mousePos.X * zoom - mouseView.X);
                scrollViewer.ScrollToVerticalOffset(mousePos.Y * zoom - mouseView.Y);
                e.Handled = true;
            }
            if (_rotationHandle != null)
            {
                Application.Current.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
                {
                    PositionHandle((FrameworkElement)_rotationHandle, (FrameworkElement)_selectedElement, new Point(0.5, 1), offsetY: 30);
                }));
            }
        }
        private void ScrollViewer_PreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            isPanning = false;
            scrollViewer.Cursor = Cursors.Arrow;
            scrollViewer.ReleaseMouseCapture();
        }
        private void ScrollViewer_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (!isPanning) return;
            Point currentPos = e.GetPosition(scrollViewer);
            double dx = currentPos.X - panStart.X;
            double dy = currentPos.Y - panStart.Y;

            scrollViewer.ScrollToHorizontalOffset(scrollViewer.HorizontalOffset - dx);
            scrollViewer.ScrollToVerticalOffset(scrollViewer.VerticalOffset - dy);

            panStart = currentPos; // обновляем стартовую точку
        }
        private void ScrollViewer_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            isPanning = true;
            panStart = e.GetPosition(scrollViewer);
            scrollViewer.Cursor = Cursors.SizeAll;
            scrollViewer.CaptureMouse();
        }
    }
}
