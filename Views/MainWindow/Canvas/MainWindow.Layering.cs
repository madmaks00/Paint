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
        private void ChangeZIndex(FrameworkElement element, ZOrderMode mode)
        {
            if (element?.Parent is not InkCanvas inkCanvas) return;

            // --- ПОДГОТОВКА СПИСКОВ (твой код) ---
            var ignoredElements = new HashSet<UIElement>();
            if (_selectionBorder != null) ignoredElements.Add(_selectionBorder);
            if (_rotationHandle != null) ignoredElements.Add(_rotationHandle);
            if (_resizeHandles != null)
                foreach (var handle in _resizeHandles) ignoredElements.Add(handle);

            var sortedChildren = inkCanvas.Children
                .OfType<UIElement>()
                .Where(e => !ignoredElements.Contains(e))
                .OrderBy(e => Panel.GetZIndex(e))
                .ThenBy(e => inkCanvas.Children.IndexOf(e))
                .ToList();

            // ============================================
            // 1. ОПРЕДЕЛЯЕМ, КАКИЕ ЭЛЕМЕНТЫ БУДУТ ЗАТРОНУТЫ
            // ============================================
            var affectedElements = new List<UIElement>();
            affectedElements.Add(element); // Сам элемент всегда участвует

            // Для StepUp/StepDown нужно найти соседа, чтобы запомнить и его тоже
            if (mode == ZOrderMode.StepUp)
            {
                int currentIndex = sortedChildren.IndexOf(element);
                if (currentIndex < sortedChildren.Count - 1)
                    affectedElements.Add(sortedChildren[currentIndex + 1]);
            }
            else if (mode == ZOrderMode.StepDown)
            {
                int currentIndex = sortedChildren.IndexOf(element);
                if (currentIndex > 0)
                    affectedElements.Add(sortedChildren[currentIndex - 1]);
            }

            // ============================================
            // 2. ЗАПОМИНАЕМ СОСТОЯНИЕ "ДО" (Capture Before)
            // ============================================
            var beforeState = new Dictionary<UIElement, (int z, int idx)>();
            foreach (var el in affectedElements)
            {
                beforeState[el] = (Panel.GetZIndex(el), inkCanvas.Children.IndexOf(el));
            }

            // ============================================
            // 3. ВЫПОЛНЯЕМ ЛОГИКУ (Твой код без изменений логики)
            // ============================================
            bool changed = false;

            switch (mode)
            {
                case ZOrderMode.ToFront:
                    maxZIndex++;
                    Panel.SetZIndex(element, maxZIndex);
                    changed = true;
                    break;

                case ZOrderMode.ToBack:
                    minZIndex--;
                    Panel.SetZIndex(element, minZIndex);
                    changed = true;
                    break;

                case ZOrderMode.StepUp:
                    {
                        int currentIndex = sortedChildren.IndexOf(element);
                        if (currentIndex >= sortedChildren.Count - 1) return;

                        var nextElement = sortedChildren[currentIndex + 1]; // Мы его уже добавили в affectedElements выше

                        int zNext = Panel.GetZIndex(nextElement);
                        int zCurrent = Panel.GetZIndex(element);

                        if (zNext == zCurrent)
                        {
                            Panel.SetZIndex(nextElement, zCurrent);
                            Panel.SetZIndex(element, zCurrent + 1);
                        }
                        else
                        {
                            Panel.SetZIndex(element, zNext);
                            Panel.SetZIndex(nextElement, zCurrent);
                        }

                        inkCanvas.Children.Remove(element);
                        int newIndex = inkCanvas.Children.IndexOf(nextElement);
                        inkCanvas.Children.Insert(newIndex + 1, element);
                        changed = true;
                        break;
                    }

                case ZOrderMode.StepDown:
                    {
                        int currentIndex = sortedChildren.IndexOf(element);
                        if (currentIndex <= 0) return;

                        var prevElement = sortedChildren[currentIndex - 1]; // Мы его уже добавили в affectedElements

                        int zPrev = Panel.GetZIndex(prevElement);
                        int zCurrent = Panel.GetZIndex(element);

                        if (zPrev == zCurrent)
                        {
                            Panel.SetZIndex(element, zPrev - 1);
                        }
                        else
                        {
                            Panel.SetZIndex(element, zPrev);
                            Panel.SetZIndex(prevElement, zCurrent);
                        }

                        inkCanvas.Children.Remove(element);
                        int newIndex = inkCanvas.Children.IndexOf(prevElement);
                        inkCanvas.Children.Insert(newIndex, element);
                        changed = true;
                        break;
                    }
            }

            if (!changed) return;

            // ============================================
            // 4. ЗАПОМИНАЕМ СОСТОЯНИЕ "ПОСЛЕ" (Capture After)
            // ============================================
            var afterState = new Dictionary<UIElement, (int z, int idx)>();
            foreach (var el in affectedElements)
            {
                // Важно: берем актуальный ZIndex и актуальный IndexOf
                afterState[el] = (Panel.GetZIndex(el), inkCanvas.Children.IndexOf(el));
            }

            var cmd = new ZOrderCommand(inkCanvas, beforeState, afterState);
            _history.ExecuteCommand(cmd);
        }
    }
}
