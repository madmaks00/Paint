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
        private bool _sidebarShown = true;
        private int _sidebarAnimationVersion;
        private void HideVisibleGeneralPanel_Click(object sender, RoutedEventArgs e)
        {
            if (HideVisibleGenPanel.Content?.ToString() == "↑" && Settings.IsChecked != true)
            {
                // СКРЫВАЕМ ПАНЕЛЬ
                ToolsPanel.Visibility = Visibility.Collapsed;
                HideVisibleGenPanel.Content = "↓";
                SidebarPanel.Visibility = Visibility.Collapsed;
            }
            else if(HideVisibleGenPanel.Content?.ToString() == "↓" && Settings.IsChecked != true)
            {
                // ПОКАЗЫВАЕМ ПАНЕЛЬ
                ToolsPanel.Visibility = Visibility.Visible;
                HideVisibleGenPanel.Content = "↑";
            }
        }
        private void CanvasOverlay_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            ManageCanvas_Click(sender, e);
        }
        private void CanvasOverlay_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            ManageCanvas_Click(sender, e);
        }
        private void UpdateHintPosition()
        {
            double viewportWidth = scrollViewer.ViewportWidth;
            double viewportHeight = scrollViewer.ViewportHeight;

            double x = scrollViewer.HorizontalOffset + viewportWidth * 0.25; // слева
            double y = scrollViewer.VerticalOffset + viewportHeight * 0.45;   // центр по вертикали

            HintText.Margin = new Thickness(x, y, 0, 0);
        }
        private void ToggleSidebar(bool show)
        {
            _sidebarShown = show;
            int version = ++_sidebarAnimationVersion;
            double from = SidebarPanel.Visibility == Visibility.Visible
                ? SidebarSlideTransform.X : -SidebarPanel.Width;
            double to = show ? 0 : -SidebarPanel.Width;
            SidebarPanel.Visibility = Visibility.Visible;
            CanvasOverlay.Visibility = Visibility.Visible;
            HintText.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            SetElementsState(!show, ToolsPanel1, ShapeTool, Colour, Files);
            var slide = new DoubleAnimation(from, to, TimeSpan.FromSeconds(0.25))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            slide.Completed += (_, _) =>
            {
                if (version != _sidebarAnimationVersion) return;
                SidebarSlideTransform.X = to;
                SidebarSlideTransform.BeginAnimation(TranslateTransform.XProperty, null);
                if (!show) SidebarPanel.Visibility = Visibility.Collapsed;
            };
            SidebarSlideTransform.BeginAnimation(TranslateTransform.XProperty, slide);
            var fade = new DoubleAnimation(CanvasOverlay.Opacity, show ? 0.82 : 0,
                TimeSpan.FromSeconds(0.2));
            fade.Completed += (_, _) =>
            {
                if (version == _sidebarAnimationVersion && !show)
                    CanvasOverlay.Visibility = Visibility.Collapsed;
            };
            CanvasOverlay.BeginAnimation(UIElement.OpacityProperty, fade);
        }
    }
}
