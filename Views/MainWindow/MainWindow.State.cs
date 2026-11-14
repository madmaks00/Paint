using System.Windows.Controls;
using System.Windows.Media;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Shapes;
using System.Collections.ObjectModel;

namespace WpfApp4
{
    public partial class MainWindow
    {
        private bool _isDraggingElements = false;
        private bool isAngleSnapLine = false;
        private bool isPanning = false;
        private bool _isClosing = false;
        private bool _isAddingUI = false;
        private bool _isDragging = false;
        private bool _isAddNewElement = false;
        private bool _isPolyLineMode = false;
        private bool _isSettingsOpen = false;
        private bool _isDrawingLine = false;
        
        private int maxZIndex = 10;
        private int minZIndex = 10;

        private double _dragStartLeft;
        private double _dragStartTop;
        private double zoom = 1.0;

        private string currentField = "field1.isf";
        private string _currentShapeType = null;
        private string _copiedElementXaml;
        private string tempImagePath = "";
        private string _tempTextStart = "";
        private string currentObjectsFile = "";

        private Point _dragStartMouse;
        private Point panStart;
        private Point startPoint;
        private Point _lastMousePosition;
        private Point _startPoint;

        private UIElement _selectedElement;
        private UIElement _rotationHandle = null;
        private Border _selectionBorder;
        private Brush _currentFill = Brushes.LightGray;
        private SelectionAdorner selectionAdorner;
        private AdornerLayer adornerLayer;
        private RadioButton _activeToolButton;

        List<FrameworkElement> _resizeHandles = new List<FrameworkElement>();
        private List<UIElement> _selectedElements = new List<UIElement>();
        private List<string> _clipboardBuffer = new List<string>();

        private Dictionary<UIElement, Point> _startDragPositions = new Dictionary<UIElement, Point>();
        
        private Polyline _currentPolyLine = null;
        private Line _currentDrawingLine;
        private UndoRedoManager _history = new UndoRedoManager();
        public enum ZOrderMode
        {
            StepUp,        // +1 позиция
            StepDown,      // -1 позиция
            ToFront,       // на передний план
            ToBack         // на задний план
        }
        public ObservableCollection<CanvasItem> Projects { get; set; } = new ObservableCollection<CanvasItem>();

        private CanvasItem _editingItem = null;
        private DateTime _lastTabPressTime = DateTime.MinValue;
    }
}
