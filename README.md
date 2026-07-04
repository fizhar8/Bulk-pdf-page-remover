# PDF Page Remover

A lightweight, standalone Windows application to remove specific pages from PDF files and save them back in place. It supports both **single-file** and **batch-folder** modes (including recursive searches).

This application runs natively on Windows 10/11 using the built-in .NET Framework 4.8, requiring **zero installations or runtime dependencies** (no Python, Node.js, or .NET SDK needed on the target computer).

---

## Features

- **Hybrid GUI/CLI**: Launches a modern, dark-themed GUI by default, or runs in the terminal when launched with command-line arguments.
- **Drag & Drop**: Drag a single PDF to load it, or drag multiple PDFs to automatically queue them in batch mode.
- **In-place Overwrite**: Safely processes and replaces the original PDF files without file locking conflicts.
- **Flexible Page Selection**: Supports syntax like:
  - `1, 3, 5` (individual pages)
  - `2-5` (ranges)
  - `last` (references the final page dynamically)
  - `3-last` (ranges ending at the last page)
- **Standalone Binary**: Compiles to a single, self-contained `PdfPageRemover.exe` with the PDF engine library (`PdfSharp.dll`) fully embedded.

---

## Build Instructions (How to Compile)

To build the executable yourself from source:

1. Open PowerShell in this project directory.
2. Run the build script:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\build.ps1
   ```
3. This script will:
   - Download the necessary dependency (`PdfSharp.dll`) from NuGet if it isn't present in your `lib/` folder.
   - Compile the C# source files using the pre-installed Windows C# compiler (`csc.exe`).
   - Embed the DLL inside the final binary.
   - Produce a single executable named `PdfPageRemover.exe` in the root folder.

---

## How to Use

### 1. GUI Mode (Graphical Interface)

Double-click `PdfPageRemover.exe` or run it from the console without arguments:
```powershell
.\PdfPageRemover.exe
```

- **Single Mode**: Drag a PDF file into the window, input the page numbers you want to delete (e.g. `1, 3-5`), and click **Process**.
- **Batch Mode**: Select a folder containing PDFs, input the page range, and process all files at once. You can also drag and drop multiple PDF files directly into the window to enter batch mode.

### 2. CLI Mode (Command Line Interface)

Run from PowerShell or CMD with the following arguments:

- **Single PDF File**:
  ```powershell
  .\PdfPageRemover.exe -f "C:\path\to\your.pdf" -p "1, 3-5, last"
  ```
- **Batch Folder (Process all PDFs in a folder)**:
  ```powershell
  .\PdfPageRemover.exe -d "C:\path\to\folder" -p "last"
  ```
- **Recursive Batch (Process all PDFs including subfolders)**:
  ```powershell
  .\PdfPageRemover.exe -d "C:\path\to\folder" -p "1" -r
  ```

#### CLI Options:
- `-f, --file` : Path to a single PDF.
- `-d, --dir` : Path to a directory containing PDFs.
- `-p, --pages` : Page selection to remove (comma-separated or ranges).
- `-r, --recursive` : Recursively process subdirectories in batch mode.
- `-h, --help` : Show help instructions.
