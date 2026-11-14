using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WpfApp4
{
    public partial class MainWindow
    {
        private static readonly JsonSerializerOptions StorageJsonOptions = new();
        private static readonly ConditionalWeakTable<BitmapSource, Lazy<string>> EncodedImages = new();
        private readonly SemaphoreSlim _documentOperations = new(1, 1);
        private readonly string _projectMetadataPath = System.IO.Path.GetFullPath("projects_metadata.json");
        private Task _projectsLoadTask = Task.CompletedTask;
        private bool _documentBusy;
        private bool _closeRequested;

        private async Task<bool> RunDocumentOperationAsync(Func<Task> operation)
        {
            await _documentOperations.WaitAsync();
            bool canvasEnabled = inkCanvas.IsEnabled;
            bool toolsEnabled = ToolsPanel.IsEnabled;
            bool sidebarEnabled = SidebarPanel.IsEnabled;
            bool overlayEnabled = NewCanvasOverlay.IsEnabled;
            Cursor previousCursor = Cursor;
            _documentBusy = true;
            inkCanvas.IsEnabled = ToolsPanel.IsEnabled = SidebarPanel.IsEnabled = false;
            NewCanvasOverlay.IsEnabled = false;
            Cursor = Cursors.AppStarting;
            CommandManager.InvalidateRequerySuggested();
            try
            {
                await _projectsLoadTask;
                await operation();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Не удалось завершить операцию: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            finally
            {
                inkCanvas.IsEnabled = canvasEnabled;
                ToolsPanel.IsEnabled = toolsEnabled;
                SidebarPanel.IsEnabled = sidebarEnabled;
                NewCanvasOverlay.IsEnabled = overlayEnabled;
                Cursor = previousCursor;
                _documentBusy = false;
                CommandManager.InvalidateRequerySuggested();
                _documentOperations.Release();
            }
        }

        private CanvasItem GetActiveProject() => Projects.FirstOrDefault(item =>
            !string.IsNullOrEmpty(item.ObjectsFileName) && string.Equals(
                System.IO.Path.Combine(AppContext.BaseDirectory, item.ObjectsFileName),
                currentObjectsFile, StringComparison.OrdinalIgnoreCase));

        private async Task SaveActiveProjectAsync(bool markSaved, bool updatePreview)
        {
            var strokes = inkCanvas.Strokes.Clone();
            var objects = CaptureCanvasObjects();
            string strokesPath = currentField;
            string objectsPath = currentObjectsFile;
            CanvasItem active = GetActiveProject();
            BitmapSource preview = updatePreview && active != null ? CaptureCanvasPreview() : null;
            string previewPath = preview == null ? null : NewPreviewPath();
            var projects = CaptureProjectMetadata(active, markSaved, previewPath);
            // Only detached strokes, plain data and frozen bitmaps cross to the worker.
            await Task.Run(() =>
            {
                if (!string.IsNullOrEmpty(strokesPath)) WriteStrokes(strokesPath, strokes);
                if (!string.IsNullOrEmpty(objectsPath)) WriteCanvasObjects(objectsPath, objects);
                if (preview != null) WritePreview(previewPath, preview);
                WriteProjectMetadata(projects);
            });
            if (active != null)
            {
                if (markSaved)
                {
                    if (!active.IsSaved) active.Description = "";
                    active.IsSaved = true;
                    sv.Tag = "Saved";
                }
                if (previewPath != null) active.ImagePath = previewPath;
                CanvasListBox.Items.Refresh();
            }
        }

        private List<CanvasItem> CaptureProjectMetadata(CanvasItem active = null, bool markSaved = false,
            string previewPath = null) => Projects.Where(item => item.IsSaved || (item == active && markSaved))
            .Select(item => new CanvasItem
            {
                Name = item.Name, Dimensions = item.Dimensions,
                Description = item == active && markSaved && !item.IsSaved ? "" : item.Description,
                ImagePath = item == active && previewPath != null ? previewPath : item.ImagePath,
                StrokesFileName = item.StrokesFileName, ObjectsFileName = item.ObjectsFileName,
                IsSaved = item.IsSaved || (item == active && markSaved)
            }).ToList();

        private Task SaveProjectsMetadataAsync()
        {
            var projects = CaptureProjectMetadata();
            return Task.Run(() => WriteProjectMetadata(projects));
        }

        private void WriteProjectMetadata(List<CanvasItem> projects) =>
            WriteAtomically(_projectMetadataPath, stream =>
                JsonSerializer.Serialize(stream, projects, StorageJsonOptions));

        // Empty strokes must also overwrite the file after erasing the last stroke.
        private static void WriteStrokes(string path, StrokeCollection strokes) =>
            WriteAtomically(path, stream => strokes.Save(stream));

        private static void WriteCanvasObjects(string path, List<CanvasObjectData> objects)
        {
            foreach (var item in objects)
                if (item.Bitmap != null) item.ImageBase64 = EncodeBitmap(item.Bitmap);
            WriteAtomically(path, stream => JsonSerializer.Serialize(stream, objects, StorageJsonOptions));
        }

        private static List<CanvasObjectData> ReadCanvasObjects(string path)
        {
            if (!File.Exists(path)) return new List<CanvasObjectData>();
            using var stream = File.OpenRead(path);
            var objects = JsonSerializer.Deserialize<List<CanvasObjectData>>(stream, StorageJsonOptions)
                ?? new List<CanvasObjectData>();
            foreach (var item in objects)
                if (!string.IsNullOrEmpty(item.ImageBase64)) item.Bitmap = DecodeBitmap(item.ImageBase64);
            return objects;
        }

        private static BitmapSource SnapshotBitmap(BitmapSource source)
        {
            if (source.IsFrozen) return source;
            var snapshot = source.CloneCurrentValue();
            snapshot.Freeze();
            return snapshot;
        }

        private static string EncodeBitmap(BitmapSource bitmap) =>
            EncodedImages.GetValue(bitmap, source => new Lazy<string>(() =>
            {
                using var stream = new MemoryStream();
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(source));
                encoder.Save(stream);
                return Convert.ToBase64String(stream.GetBuffer(), 0, checked((int)stream.Length));
            })).Value;

        private static BitmapSource DecodeBitmap(string encoded)
        {
            using var stream = new MemoryStream(Convert.FromBase64String(encoded), false);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            EncodedImages.Add(bitmap, new Lazy<string>(() => encoded));
            return bitmap;
        }

        private static void WriteAtomically(string path, Action<Stream> write)
        {
            string fullPath = System.IO.Path.GetFullPath(path);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fullPath));
            string temporaryPath = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write,
                    FileShare.None, 65536, FileOptions.SequentialScan)) write(stream);
                File.Move(temporaryPath, fullPath, true);
            }
            finally { if (File.Exists(temporaryPath)) File.Delete(temporaryPath); }
        }
    }
}
