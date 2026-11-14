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
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            WorkspaceGrid.SizeChanged += (s, e) =>
            {
                UpdateHintPosition();
            };

            SidebarPanel.SizeChanged += (s, e) =>
            {
                UpdateHintPosition();
            };
            // Настройки InkCanvas
            inkCanvas.EditingMode = InkCanvasEditingMode.None;

            // Display the editor before reading saved project metadata.
            CanvasListBox.ItemsSource = Projects;
            CanvasListBox.SelectionChanged += (_, _) => CommandManager.InvalidateRequerySuggested();
            CreateEmptyProject(2000, 2000);
            _projectsLoadTask = LoadProjectsMetadataAsync();

            // 3. Подписка на события (Один раз!)
            this.PreviewKeyDown += MainWindow_PreviewKeyDown;
            this.KeyUp += MainWindow_KeyUp;

            // ScrollViewer
            scrollViewer.PreviewMouseWheel += ScrollViewer_PreviewMouseWheel;
            scrollViewer.PreviewMouseRightButtonDown += ScrollViewer_PreviewMouseRightButtonDown;
            scrollViewer.PreviewMouseRightButtonUp += ScrollViewer_PreviewMouseRightButtonUp;
            scrollViewer.PreviewMouseMove += ScrollViewer_PreviewMouseMove;

            // InkCanvas
            inkCanvas.PreviewMouseLeftButtonDown += InkCanvas_PreviewMouseLeftButtonDown;
            inkCanvas.PreviewMouseRightButtonDown += InkCanvas_PreviewMouseRightButtonDown;
            inkCanvas.MouseMove += inkCanvas_MouseMove;
            inkCanvas.MouseLeftButtonUp += inkCanvas_MouseLeftButtonUp;
            inkCanvas.StrokeCollected += InkCanvas_StrokeCollected;

            HistoryUndoChanged += OnUndoStateChanged;
            HistoryRedoChanged += OnRedoStateChanged;
            // Анимация появления
            this.Opacity = 0;
            this.Loaded += MainWindow_Loaded;
        }
    }
}
