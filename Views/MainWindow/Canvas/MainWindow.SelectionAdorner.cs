using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace WpfApp4
{
    public partial class MainWindow
    {
        public class SelectionAdorner : Adorner
        {
            private Rect rect;

            public SelectionAdorner(UIElement adornedElement) : base(adornedElement)
            {
                this.IsHitTestVisible = false;
            }

            public void Update(Rect newRect)
            {
                rect = newRect;
                InvalidateVisual();
            }

            protected override void OnRender(DrawingContext drawingContext)
            {
                SolidColorBrush fill = new SolidColorBrush(Color.FromArgb(50, 30, 144, 255));
                Pen pen = new Pen(Brushes.DodgerBlue, 1);

                drawingContext.DrawRectangle(fill, pen, rect);
            }
        }
    }
}
