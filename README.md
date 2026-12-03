# Paint

**A Windows drawing and annotation app built with WPF.** Create a canvas with ink, shapes, text and images, save it as an editable project, then export the result as PNG or JPEG.

![Paint canvas walkthrough showing drawing and editing](docs/media/demo.gif)

## Try it locally

Use Windows and the .NET 8 SDK.

```powershell
dotnet run --project .\WpfApp4.csproj
```

For Visual Studio, open `WpfApp4.sln` with the **.NET desktop development** workload installed. Try a short workflow: create a canvas, add ink and a shape, undo the last action, save the project, reopen it, and export a PNG.

## Engineering choices

- **A separate project browser.** Project cards load asynchronously and use virtualization. The project panel overlays the canvas and preserves the document viewport and zoom.
- **Faithful source documents.** WPF ink stays in its native format, and embedded images are kept as lossless PNG project data. Smaller card previews reduce project-list work while preserving export resolution.
- **Responsive persistence.** The app captures canvas state before encoding and writing in the background, sequences concurrent saves, and replaces saved files only after temporary files are ready.
- **Separate editing concerns.** Canvas manipulation, history, keyboard input, and persistence live in focused partial class files.

| Area | Source |
| --- | --- |
| Canvas tools and transforms | [Canvas](Views/MainWindow/Canvas/) |
| Undo and redo | [History](Views/MainWindow/History/) |
| Documents, projects and export | [Persistence](Views/MainWindow/Persistence/) · [Projects](Views/MainWindow/Projects/) |
| Styling and color picker | [Resources](Resources/) · [Color picker](Views/ColorPicker/) |

See the [original technical notes](docs/reference-ru.md) for project-format compatibility, keyboard entry points, and the large-canvas design. [License](LICENSE)
