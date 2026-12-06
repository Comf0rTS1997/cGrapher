<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/images/banner-dark.png">
    <img alt="cGrapher — A diagram editor on an endless canvas." src="docs/images/banner-light.png" width="100%">
  </picture>
</h1>

A diagram editor for Windows: shapes, wires and sections on an endless canvas. Built with WinUI 3.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/images/screenshot-dark.png">
    <img alt="cGrapher editing a release-pipeline flowchart with sections, shapes and labelled wires, with the properties pane open." src="docs/images/screenshot-light.png" width="100%">
  </picture>
</p>

## Features

- Shapes, sections and wires (elbow, curved or straight) with snap to grid and smart guides.
- Properties pane for text, style, colors and shape; minimap and zoom.
- Export to PNG, JPEG, BMP, TIFF, GIF, SVG and PDF.
- Offline: no network connections, see [docs/PRIVACY.md](docs/PRIVACY.md).

## Build

```
dotnet build cGrapher.slnx
dotnet test cGrapher.slnx
```

Requires Windows 10 version 2004 or later and the .NET 11 SDK.

## License

MIT, see [LICENSE](LICENSE).
