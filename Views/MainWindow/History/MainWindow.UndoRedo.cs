using System.Windows.Controls;
using System.Windows.Media;
using System.Windows;
using System.Windows.Shapes;
using System.Windows.Ink;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Data;
using System.Diagnostics;
using System.Globalization;
using Microsoft.Win32;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Imaging;

namespace WpfApp4
{
    public partial class MainWindow
    {

        static void OnHistoryChangedUndo(bool newValue)
        {
            HistoryUndoChanged?.Invoke(newValue);
        }

        static bool _hasElementHistoryUndo = false;
        static bool _hasElementHistoryRedo = false;
        public static event Action<bool> HistoryUndoChanged;
        public static event Action<bool> HistoryRedoChanged;
        public static bool HasElementHistoryUndo
        {
            get => _hasElementHistoryUndo;
            set
            {
                if (_hasElementHistoryUndo == value)
                    return;

                _hasElementHistoryUndo = value;
                OnHistoryChangedUndo(value); // отслеживаем
            }
        }
        static void OnHistoryChangedRedo(bool newValue)
        {
            HistoryRedoChanged?.Invoke(newValue);
        }

        public static bool HasElementHistoryRedo
        {
            get => _hasElementHistoryRedo;
            set
            {
                if (_hasElementHistoryRedo == value)
                    return;

                _hasElementHistoryRedo = value;
                OnHistoryChangedRedo(value); // отслеживаем
            }
        }
        public interface IUndoCommand
        {
            void Execute();
            void UnExecute();
        }
        public class UndoRedoManager
        {
            private readonly Stack<IUndoCommand> _undoStack = new Stack<IUndoCommand>();
            private readonly Stack<IUndoCommand> _redoStack = new Stack<IUndoCommand>();

            public void ExecuteCommand(IUndoCommand command)
            {
                command.Execute();       // Сразу выполняем
                _undoStack.Push(command); // Запоминаем
                _redoStack.Clear();       // Очищаем хвост Redo
                HasElementHistoryUndo = true;
            }

            public void Undo()
            {

                if (_undoStack.Count > 0)
                {
                    var cmd = _undoStack.Pop();
                    cmd.UnExecute();
                    _redoStack.Push(cmd);
                    if (_undoStack.Count == 0)
                    {
                        HasElementHistoryUndo = false;
                    }
                    HasElementHistoryRedo = true;
                }
            }

            public void Redo()
            {
                if (_redoStack.Count > 0)
                {
                    var cmd = _redoStack.Pop();
                    cmd.Execute();
                    _undoStack.Push(cmd);
                    if (_redoStack.Count == 0)
                    {
                        HasElementHistoryRedo = false;
                    }
                    HasElementHistoryUndo = true;
                }
            }

            public void Reset()
            {
                _undoStack.Clear();
                _redoStack.Clear();
            }
        }
        public class AddElementCommand : IUndoCommand
        {
            private readonly InkCanvas _canvas; // Ссылка на канвас
            private readonly UIElement _element; // Ссылка на наш Image

            public AddElementCommand(InkCanvas canvas, UIElement element)
            {
                _canvas = canvas;
                _element = element;
            }

            // Это сработает при Ctrl+Y (или при первом добавлении)
            public void Execute()
            {
                if (!_canvas.Children.Contains(_element))
                {
                    _canvas.Children.Add(_element);
                }
            }

            // Это сработает при Ctrl+Z
            public void UnExecute()
            {
                if (_canvas.Children.Contains(_element))
                {
                    
                    _canvas.Children.Remove(_element);
                }
            }
        }
        public class MoveElementCommand : IUndoCommand
        {
            private readonly UIElement _element;
            private readonly double _oldLeft;
            private readonly double _oldTop;
            private readonly double _newLeft;
            private readonly double _newTop;

            public MoveElementCommand(UIElement element, double oldLeft, double oldTop, double newLeft, double newTop)
            {
                _element = element;
                _oldLeft = oldLeft;
                _oldTop = oldTop;
                _newLeft = newLeft;
                _newTop = newTop;
            }

            public void Execute()
            {
                InkCanvas.SetLeft(_element, _newLeft);
                InkCanvas.SetTop(_element, _newTop);
            }

            public void UnExecute()
            {
                InkCanvas.SetLeft(_element, _oldLeft);
                InkCanvas.SetTop(_element, _oldTop);
            }
        }
        public class ResizeElementCommand : IUndoCommand
        {
            private readonly FrameworkElement _element;

            // Старые параметры
            private readonly double _oldWidth, _oldHeight, _oldLeft, _oldTop;

            // Новые параметры
            private readonly double _newWidth, _newHeight, _newLeft, _newTop;

            public ResizeElementCommand(FrameworkElement element,
                double oW, double oH, double oL, double oT,
                double nW, double nH, double nL, double nT)
            {
                _element = element;
                _oldWidth = oW; _oldHeight = oH; _oldLeft = oL; _oldTop = oT;
                _newWidth = nW; _newHeight = nH; _newLeft = nL; _newTop = nT;
            }

            public void Execute()
            {
                SetValues(_newWidth, _newHeight, _newLeft, _newTop);
            }

            public void UnExecute()
            {
                SetValues(_oldWidth, _oldHeight, _oldLeft, _oldTop);
            }

            private void SetValues(double w, double h, double l, double t)
            {
                _element.Width = w;
                _element.Height = h;
                InkCanvas.SetLeft(_element, l);
                InkCanvas.SetTop(_element, t);

                // Если это картинка, убеждаемся, что она растягивается
                if (_element is Image img)
                {
                    img.Stretch = System.Windows.Media.Stretch.Fill;
                }
            }
        }
        public class AddStrokeCommand : IUndoCommand
        {
            private readonly InkCanvas _canvas;
            private readonly Stroke _stroke;

            public AddStrokeCommand(InkCanvas canvas, Stroke stroke)
            {
                _canvas = canvas;
                _stroke = stroke;
            }

            // Выполнить (или вернуть штрих при Redo)
            public void Execute()
            {
                // Проверка нужна, потому что при событии StrokeCollected штрих УЖЕ есть на канвасе.
                // Мы не хотим добавлять дубликат.
                if (!_canvas.Strokes.Contains(_stroke))
                {
                    _canvas.Strokes.Add(_stroke);
                }
            }

            // Отменить (удалить штрих при Undo)
            public void UnExecute()
            {
                if (_canvas.Strokes.Contains(_stroke))
                {
                    _canvas.Strokes.Remove(_stroke);
                }
            }
        }
        public class ChangeFillCommand : IUndoCommand
        {
            private readonly Shape _shape;
            private readonly Brush _oldBrush;
            private readonly Brush _newBrush;

            public ChangeFillCommand(Shape shape, Brush oldBrush, Brush newBrush)
            {
                _shape = shape;
                _oldBrush = oldBrush;
                _newBrush = newBrush;
            }

            public void Execute() => _shape.Fill = _newBrush;
            public void UnExecute() => _shape.Fill = _oldBrush;
        }
        public class ChangeStrokeCommand : IUndoCommand
        {
            private readonly Shape _shape;
            private readonly Brush _oldBrush;
            private readonly Brush _newBrush;

            public ChangeStrokeCommand(Shape shape, Brush oldBrush, Brush newBrush)
            {
                _shape = shape;
                _oldBrush = oldBrush;
                _newBrush = newBrush;
            }

            public void Execute() => _shape.Stroke = _newBrush;
            public void UnExecute() => _shape.Stroke = _oldBrush;
        }
        public class ChangeThicknessCommand : IUndoCommand
        {
            private readonly Shape _shape;
            private readonly double _oldThickness;
            private readonly double _newThickness;

            public ChangeThicknessCommand(Shape shape, double oldThickness, double newThickness)
            {
                _shape = shape;
                _oldThickness = oldThickness;
                _newThickness = newThickness;
            }

            public void Execute() => _shape.StrokeThickness = _newThickness;
            public void UnExecute() => _shape.StrokeThickness = _oldThickness;
        }
        public class EditLineCommand : IUndoCommand
        {
            private readonly Line _line;

            // Старые параметры
            private readonly double _oldLeft, _oldTop;
            private readonly double _oldX1, _oldY1, _oldX2, _oldY2;

            // Новые параметры
            private readonly double _newLeft, _newTop;
            private readonly double _newX1, _newY1, _newX2, _newY2;

            public EditLineCommand(Line line,
                double oldLeft, double oldTop, double oldX1, double oldY1, double oldX2, double oldY2,
                double newLeft, double newTop, double newX1, double newY1, double newX2, double newY2)
            {
                _line = line;

                _oldLeft = oldLeft; _oldTop = oldTop;
                _oldX1 = oldX1; _oldY1 = oldY1; _oldX2 = oldX2; _oldY2 = oldY2;

                _newLeft = newLeft; _newTop = newTop;
                _newX1 = newX1; _newY1 = newY1; _newX2 = newX2; _newY2 = newY2;
            }

            public void Execute()
            {
                UpdateLine(_newLeft, _newTop, _newX1, _newY1, _newX2, _newY2);
            }

            public void UnExecute()
            {
                UpdateLine(_oldLeft, _oldTop, _oldX1, _oldY1, _oldX2, _oldY2);
            }

            private void UpdateLine(double left, double top, double x1, double y1, double x2, double y2)
            {
                // Восстанавливаем позицию самого контрола
                InkCanvas.SetLeft(_line, left);
                InkCanvas.SetTop(_line, top);

                // Восстанавливаем геометрию
                _line.X1 = x1;
                _line.Y1 = y1;
                _line.X2 = x2;
                _line.Y2 = y2;
            }
        }
        public class ZOrderCommand : IUndoCommand
        {
            // Структура для хранения полного состояния элемента
            private struct ElementState
            {
                public UIElement Element;
                public int ZIndex;
                public int ChildIndex; // Позиция в массиве Children
            }

            private readonly InkCanvas _canvas;
            private readonly List<ElementState> _undoStates = new List<ElementState>();
            private readonly List<ElementState> _redoStates = new List<ElementState>();

            // Конструктор принимает списки элементов ДО и ПОСЛЕ
            public ZOrderCommand(InkCanvas canvas, List<UIElement> elements)
            {
                _canvas = canvas;

                // В момент создания команды мы считаем, что изменение УЖЕ произошло (для Redo),
                // но нам нужно было сохранить состояние ДО (передадим его снаружи или сохраним тут).
                // Чтобы упростить: мы будем передавать готовые списки состояний.
            }

            // Более удобный конструктор
            public ZOrderCommand(InkCanvas canvas,
                                 Dictionary<UIElement, (int z, int idx)> before,
                                 Dictionary<UIElement, (int z, int idx)> after)
            {
                _canvas = canvas;

                foreach (var kvp in before)
                {
                    _undoStates.Add(new ElementState { Element = kvp.Key, ZIndex = kvp.Value.z, ChildIndex = kvp.Value.idx });
                }
                foreach (var kvp in after)
                {
                    _redoStates.Add(new ElementState { Element = kvp.Key, ZIndex = kvp.Value.z, ChildIndex = kvp.Value.idx });
                }
            }

            public void Execute()
            {
                ApplyState(_redoStates);
            }

            public void UnExecute()
            {
                ApplyState(_undoStates);
            }

            private void ApplyState(List<ElementState> states)
            {
                // Сортируем по индексу, чтобы вставлять элементы в правильном порядке
                // (сначала те, что должны быть в начале списка)
                states.Sort((a, b) => a.ChildIndex.CompareTo(b.ChildIndex));

                foreach (var state in states)
                {
                    // 1. Восстанавливаем ZIndex
                    Panel.SetZIndex(state.Element, state.ZIndex);

                    // 2. Восстанавливаем позицию в коллекции Children
                    if (_canvas.Children.Contains(state.Element))
                    {
                        int currentIndex = _canvas.Children.IndexOf(state.Element);

                        // Если элемент не на своем месте
                        if (currentIndex != state.ChildIndex)
                        {
                            _canvas.Children.Remove(state.Element);

                            // Защита от выхода за пределы (на всякий случай)
                            int insertIndex = state.ChildIndex;
                            if (insertIndex > _canvas.Children.Count) insertIndex = _canvas.Children.Count;

                            _canvas.Children.Insert(insertIndex, state.Element);
                        }
                    }
                }
            }
        }
        public class AddBatchElementsCommand : IUndoCommand
        {
            private readonly InkCanvas _canvas;
            private readonly List<UIElement> _elements;

            // Конструктор принимает список элементов
            public AddBatchElementsCommand(InkCanvas canvas, List<UIElement> elements)
            {
                _canvas = canvas;
                // Создаем копию списка, чтобы ссылка не потерялась
                _elements = new List<UIElement>(elements);
            }

            public void Execute()
            {
                foreach (var el in _elements)
                {
                    if (!_canvas.Children.Contains(el))
                    {
                        _canvas.Children.Add(el);
                    }
                }
            }

            public void UnExecute()
            {
                foreach (var el in _elements)
                {
                    if (_canvas.Children.Contains(el))
                    {
                        _canvas.Children.Remove(el);
                    }
                }
            }
        }
        public class SetBackgroundCommand : IUndoCommand
        {
            private readonly InkCanvas _canvas;
            private readonly Brush _oldBackground;
            private readonly Brush _newBackground;

            public SetBackgroundCommand(InkCanvas canvas, Brush newBackground)
            {
                _canvas = canvas;
                _oldBackground = canvas.Background; // Запоминаем текущий фон
                _newBackground = newBackground;
            }

            public void Execute()
            {
                _canvas.Background = _newBackground;
            }

            public void UnExecute()
            {
                _canvas.Background = _oldBackground;
            }
        }
        public class RemoveBatchElementsCommand : IUndoCommand
        {
            private readonly InkCanvas _canvas;
            private readonly List<UIElement> _elements;

            public RemoveBatchElementsCommand(InkCanvas canvas, List<UIElement> elements)
            {
                _canvas = canvas;
                // Создаем копию списка, чтобы зафиксировать именно те элементы, которые удаляем сейчас
                _elements = new List<UIElement>(elements);
            }

            // Срабатывает при нажатии Delete (или Redo)
            public void Execute()
            {
                foreach (var el in _elements)
                {
                    if (_canvas.Children.Contains(el))
                    {
                        _canvas.Children.Remove(el);
                    }
                }
            }

            // Срабатывает при Ctrl+Z (восстанавливаем удаленное)
            public void UnExecute()
            {
                foreach (var el in _elements)
                {
                    if (!_canvas.Children.Contains(el))
                    {
                        _canvas.Children.Add(el);
                    }
                }
            }
        }
        public class MoveBatchElementsCommand : IUndoCommand
        {
            // Словари: Элемент -> Координата (X, Y)
            private readonly Dictionary<UIElement, Point> _oldPositions;
            private readonly Dictionary<UIElement, Point> _newPositions;

            public MoveBatchElementsCommand(Dictionary<UIElement, Point> oldPos, Dictionary<UIElement, Point> newPos)
            {
                // Мы создаем НОВЫЙ словарь на основе старого.
                // Это называется "создать копию". Теперь, если очистить oldPos снаружи,
                // _oldPositions внутри команды останется целым.
                _oldPositions = new Dictionary<UIElement, Point>(oldPos);
                _newPositions = new Dictionary<UIElement, Point>(newPos);
            }

            public void Execute()
            {
                ApplyPositions(_newPositions);
            }

            public void UnExecute()
            {
                ApplyPositions(_oldPositions);
            }

            private void ApplyPositions(Dictionary<UIElement, Point> positions)
            {
                foreach (var kvp in positions)
                {
                    var element = kvp.Key;
                    var point = kvp.Value;

                    // Если элемента уже нет на канвасе (например, удалили другим путем), пропускаем
                    if (element is FrameworkElement fe && fe.Parent != null)
                    {
                        InkCanvas.SetLeft(element, point.X);
                        InkCanvas.SetTop(element, point.Y);
                    }
                }
            }
        }
        public class RotateElementCommand : IUndoCommand
        {
            private readonly FrameworkElement _element;        // Сам объект
            private readonly FrameworkElement _selectionBorder; // Рамка выделения (чтобы она тоже крутилась при Ctrl+Z)
            private readonly double _oldAngle;
            private readonly double _newAngle;

            public RotateElementCommand(FrameworkElement element, FrameworkElement selectionBorder, double oldAngle, double newAngle)
            {
                _element = element;
                _selectionBorder = selectionBorder;
                _oldAngle = oldAngle;
                _newAngle = newAngle;
            }

            public void Execute()
            {
                SetAngle(_newAngle);
            }

            public void UnExecute()
            {
                SetAngle(_oldAngle);
            }

            private void SetAngle(double angle)
            {
                // 1. Крутим сам объект
                ApplyAngle(_element, angle);

                // 2. Если есть рамка выделения, крутим и её, чтобы визуально совпадало
                if (_selectionBorder != null && _selectionBorder.Visibility == Visibility.Visible)
                {
                    ApplyAngle(_selectionBorder, angle);
                }
            }

            // Вспомогательный метод для установки угла безопасным способом
            private void ApplyAngle(FrameworkElement target, double angle)
            {
                if (target == null) return;

                // Пытаемся найти существующий RotateTransform
                RotateTransform rt = null;

                if (target.RenderTransform is RotateTransform r)
                {
                    rt = r;
                }
                else if (target.RenderTransform is TransformGroup group)
                {
                    foreach (var child in group.Children)
                    {
                        if (child is RotateTransform rChild)
                        {
                            rt = rChild;
                            break;
                        }
                    }
                }

                // Если нашли — меняем угол
                if (rt != null)
                {
                    rt.Angle = angle;
                }
            }
        }
        public class EditTextCommand : IUndoCommand
        {
            private readonly TextBox _textBox;
            private readonly string _oldText;
            private readonly string _newText;

            public EditTextCommand(TextBox textBox, string oldText, string newText)
            {
                _textBox = textBox;
                _oldText = oldText;
                _newText = newText;
            }

            public void Execute()
            {
                _textBox.Text = _newText;
                // Возвращаем фокус и курсор в конец, если нужно (опционально)
                // _textBox.CaretIndex = _textBox.Text.Length;
            }

            public void UnExecute()
            {
                _textBox.Text = _oldText;
            }
        }
        private void OnUndoStateChanged(bool value)
        {
            Undobtn.IsEnabled = value;
            Undobtn.Opacity = value ? 1 : 0.35;
        }
        private void OnRedoStateChanged(bool value)
        {
            Redobtn.IsEnabled = value;
            Redobtn.Opacity = value ? 1 : 0.35;
        }
        private void InkCanvas_StrokeCollected(object sender, InkCanvasStrokeCollectedEventArgs e)
        {
            // 1. Создаем команду, передавая ей только что нарисованный штрих (e.Stroke)
            var command = new AddStrokeCommand(inkCanvas, e.Stroke);

            // 2. Добавляем в историю
            _history.ExecuteCommand(command);
        }
        private void Undo_Click(object sender, RoutedEventArgs e)
        {
            _history.Undo();
        }
        private void Redo_Click(object sender, RoutedEventArgs e)
        {
            _history.Redo();
        }
    }
}
