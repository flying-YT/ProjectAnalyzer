# **Project Analyzer**

[![NuGet Version](https://img.shields.io/nuget/v/ProjectAnalyzer.Core.svg)](https://www.nuget.org/packages/ProjectAnalyzer.Core)
[![NuGet Downloads](https://img.shields.io/nuget/dt/ProjectAnalyzer.Core.svg)](https://www.nuget.org/packages/ProjectAnalyzer.Core)

[日本語](README.md) | **English**

📥 **[Download the latest release](https://github.com/flying-YT/ProjectAnalyzer/releases/latest)** | 📦 **[NuGet package](https://www.nuget.org/packages/ProjectAnalyzer.Core)**

### **Hand a whole folder of design documents to your company's AI.**

Project Analyzer turns a folder that mixes Excel, Word and PowerPoint design documents, meeting minutes and source code into **Markdown that you can hand straight to NotebookLM and other AI tools**.
Text inside screenshots pasted into those documents is captured as well, through OCR.

![A folder of design documents converted and handed to NotebookLM, which is asked about mismatches between the design and the source code](https://raw.githubusercontent.com/flying-YT/ProjectAnalyzer/master/docs/images/before-after.png)

*Left: the structure of the converted demo folder of design documents (Excel, Word, PowerPoint, source) / Right: NotebookLM pointing out mismatches across the design documents, meeting minutes and source code (the demo is in Japanese)*

## **Who Is It For?**

* The AI you are allowed to use at work is limited to **NotebookLM** (or another specific service such as Copilot)
* Installing new tools requires a request or approval, so you cannot just try things out
* You have taken over a project with a large number of Excel designs, Word specifications, meeting minutes and source files, and need the big picture
* You want to **see for yourself what will be handed to the AI** before you upload it

On the other hand, if you can freely use AI tools such as Claude Code or Cursor that read your files directly, you may not need this tool.

## **Try It in Three Steps**

1. Download the zip from the [Releases page](https://github.com/flying-YT/ProjectAnalyzer/releases/latest) and extract it (the .NET runtime is bundled, so nothing needs to be installed).
2. Run it on the folder you want to convert.

   ```cmd
   ProjectAnalyzer.Cli.exe "C:\docs\equipment-lending" "C:\docs\output" --enable-ocr --sanitize-html --no-codeblock
   ```

3. Add the generated `00_ProjectTree.md` and `01_ProjectContext.md` to NotebookLM as sources, and ask your questions.

> [!TIP]
> These three options (`--enable-ocr --sanitize-html --no-codeblock`) are the **recommended settings for NotebookLM**. With `--no-codeblock`, each file's content is written only once, which roughly halves the output size.

<!-- TODO: Demo GIF (docs/images/demo.gif): run the command -> output files -> ask NotebookLM -->

## **Why Convert First?**

If you only need the AI to read one or two files, most AI services let you upload files such as Word documents directly. However, **NotebookLM, for example, accepts Word, PowerPoint and PDF files but not Excel (.xlsx)** (as of November 2026; you need to convert to Google Sheets or similar). Project Analyzer helps when **there are many documents, including Excel files**, and when **you want to check the content before handing it over**.

| Aspect | Uploading files directly | Converting with Project Analyzer |
| --- | --- | --- |
| Number of files | Easily hits each service's upload or source limits | Hundreds of files fit into a few Markdown files |
| Folder structure | Often lost (the AI cannot tell where a document lives) | Kept, with a tree and relative paths |
| Text in pasted images | Not read by some services | Extracted as text through OCR |
| Checking before upload | You cannot see how the AI interpreted the files | Review the generated Markdown, and edit it if needed, before uploading |
| Repeated use | Upload by hand every time the documents change | Regenerate with the same command and share it with your team |
| Runtime | — | Runs as a single executable; the conversion stays on your machine |

## **Overview**

**Project Analyzer** is a .NET-based command-line tool and class library that analyzes the structure and content of a specified project folder **or GitHub repository** and outputs it as a Markdown file, making it easily consumable as context for AI (LLMs).

Besides source code, it **reads Word, Excel, PowerPoint and OneNote files**, so you can give the AI the context of the entire project, including specifications and design documents. It runs standalone as a CLI, and it can also be embedded in your own application as a NuGet package (ProjectAnalyzer.Core).

## **Example Usage**

The source code of a web application built with this library is publicly available. You can reference it as a real-world integration example.

**[ProjectAnalyzer Web Service](https://github.com/flying-YT/ProjectAnalyzerWebService)**

## **Key Features**

* **🐙 Direct GitHub Repository Analysis:** Simply specify a GitHub repository URL, and it will automatically clone it to a temporary folder and run the analysis. This saves you the trouble of manually running `git clone` and allows you to quickly contextualize remote repositories.
* **📁 Folder Tree Generation:** Outputs the hierarchical structure of the project's folders and files in a tree format to `00_ProjectTree.md`.
* **📄 Integrated Context Generation:** Aggregates the contents of all source files in the project into a single Markdown file (`01_ProjectContext.md`) with syntax highlighting and folding capabilities. For large projects, it automatically splits the output into multiple files.
* **⚙️ Flexible Exclusion Settings:** You can easily specify files or folders to exclude from the analysis using a `.projectanalyzerignore` file. Common folders like `bin`, `obj`, and `.git`, as well as the OneNote recycle bin (`OneNote_RecycleBin`), are excluded by default.
* **💻 Flexible Usage (CLI / DLL):** It can be run standalone as a CLI tool (EXE file), or you can integrate the core logic (`ProjectAnalyzer.Core`) into your own projects as a DLL or NuGet package.
* **🧠 In-Memory Result Retrieval (When using DLL):** You can directly receive the analyzed text data in memory without writing to a file. It also provides an option to omit Markdown code block backticks (\`\`\`), making integration with other systems easy.
* **🛡️ HTML Sanitization for NotebookLM:** By specifying the `--sanitize-html` option, HTML tags (e.g., `<details>`, `<div>`) included in the output are converted to a harmless format (full-width characters like `＜details＞`) to prevent AI from misinterpreting the code.
* **⚡ Per-File Parallel Processing:** Content generation is executed in parallel on a per-file basis, leveraging multi-core CPUs to speed up the analysis. This is especially effective for a large number of files involving heavy work such as OCR (`--enable-ocr`). The degree of parallelism is automatically capped at the number of logical processors, and the output order and content remain identical to sequential execution.
* **📎 Automatic Skipping and Copying of Unsupported Files:** Files that cannot be read as text, such as PDFs and images, are automatically excluded from content extraction so that mojibake never leaks into the output. The originals are copied into the `02_SkippedFiles/` folder of the output, preserving the original directory structure, so a PDF can be uploaded to an AI tool directly.
* **🔗 Symbolic Links Are Not Followed:** Symbolic links (including Windows junctions) are excluded from content extraction. A link pointing outside the analyzed folder never leaks its target into the output, and a link that loops never makes the traversal hang. The link itself is still listed in the folder tree, annotated with `[symbolic link, not followed]`.
* **📊 Structure-Preserving Word Tables:** Word tables are extracted as Markdown tables, including tables placed inside text boxes and shapes. A nested table (a table within a table), which Markdown cannot express, is emitted as a standalone table right after the outer one with a reference left in the cell, so the row and column relationships are never lost.
* **📓 OneNote Notebooks:** Reads OneNote section files (.one) and notebook exports (.onepkg), emitting each page under a `### Section > Page` heading. Tables, lists and in-page headings are preserved, and images carry the OCR text OneNote itself stored. No OneNote installation is needed, and it runs on Windows, Linux and macOS.
* **✂️ Section-Aware Splitting by Size:** To fit the upload limits of tools such as NotebookLM, the output Markdown is split to stay within the threshold given by `--max-size`. Splitting happens only at section boundaries — Excel sheets, PowerPoint slides, Word headings and OneNote pages — so content is never cut off mid-section. Each split file repeats the file name and relative path as a shared header.

## **Requirements**

* **.NET Runtime or SDK** (**version 8.0 or later**; .NET 6 / 7 are not supported as of v1.4.0 / SDK is required for development or running from source code)

### 📷 About the OCR Feature (--enable-ocr)

![Text in a screen mockup pasted into Excel, extracted as text through OCR](https://raw.githubusercontent.com/flying-YT/ProjectAnalyzer/master/docs/images/ocr-comparison.png)

*Right: an image pasted into an Excel screen design document / Left: the converted Markdown. Even the error message inside the image is captured as text.*

As of v1.4.0, text in images is extracted by running the **PP-OCRv6 small** model from [PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR) (ONNX format, about 31MB) on [ONNX Runtime](https://onnxruntime.ai/), called from .NET through [RapidOcrNet](https://github.com/BobLd/RapidOcrNet). A single model recognizes many languages, including Japanese and English.

* **No OS-level installation is required.** Windows, Linux and macOS all work with only the libraries and models included in the NuGet package.
* Tesseract, used up to v1.3.2, is no longer used. Installing Tesseract (apt / brew) and placing tessdata, as required by earlier versions, are no longer necessary.
* Vector images such as EMF/WMF are not OCR'd (the output shows `[OCR Skipped: unsupported image format]`).

> 💡 **About performance:** OCR is CPU-intensive, but this tool processes files in parallel, which greatly reduces processing time on multi-core machines (the degree of parallelism is automatically capped at the number of logical processors). The OCR engine is pinned to a single internal thread, so the two levels of parallelism never compete and slow each other down. This is configured per ONNX Runtime session; no process-wide environment variables are changed.

#### Building from source
The model files (`src/ProjectAnalyzer.Core/ocr-models/`) are not committed to the repository. They are downloaded automatically on the first build and verified by SHA256 hash (an internet connection is required).

## **⚠️ Limitations**

* The OCR models (ONNX files) are loaded from the `ocr-models/` folder next to the executable. When using .NET single-file deployment (PublishSingleFile=true), specify the following properties as well so that the models and native libraries are bundled into the single file.
  ```bash
  dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true
  ```
* Vertical Japanese text is recognized character by character, but the reading order of the columns may not be output correctly.

## **Usage**

### **1. Setup**

To use it as a CLI tool, download the executable from the [**Releases page**](https://github.com/flying-YT/ProjectAnalyzer/releases/latest), or prepare the source code in your local environment.

| File to download | Target platform |
| --- | --- |
| `ProjectAnalyzer-vX.Y.Z-win-x64.zip` | Windows (x64) |
| `ProjectAnalyzer-vX.Y.Z-linux-x64.zip` | Linux (x64) |

Extract the zip and run `ProjectAnalyzer.Cli.exe` (`ProjectAnalyzer.Cli` on Linux). The .NET runtime is bundled, so no separate installation is required.

To integrate it into your own project, add `ProjectAnalyzer.Core` via NuGet or other package managers.

### **2. Exclusion Settings (Optional)**

If there are files or folders you do not want to analyze, create a `.projectanalyzerignore` file in the root directory of the target project and write the items to exclude, one per line.

* Lines starting with `#` are ignored as comments.
* The syntax is close to `.gitignore`. Matching is case-insensitive.
  * An entry without `/`, such as `node_modules` or `*.log`, excludes any file or folder with a matching name **at any depth**.
  * An entry with `/`, such as `wwwroot/lib`, is treated as a **path relative to the analyzed folder** (a `lib` folder elsewhere, such as `src/lib`, is not excluded). A leading `/` limits it to the top level (e.g. `/docs`).
  * A trailing `/` matches folders only (e.g. `build/`).
  * `*` matches any characters and `?` matches any single character (neither crosses a folder separator). `**` matches any number of folders (e.g. `**/temp`, `logs/**`).
  * A leading `!` brings back what an earlier line excluded (the last matching line wins). The contents of a folder excluded as a whole cannot be brought back, so exclude the folder's contents instead, as in `old/*`.
  * `\` can be used as a separator too. Write names starting with `!` or `#` as `\!` and `\#`. `[ ]` are treated as literal characters, not wildcards.
* **Items excluded by default:** `bin`, `obj`, `.vs`, `.git`, `OneNote_RecycleBin`, output folders, `.projectanalyzerignore`

**Example `.projectanalyzerignore`:**

```text
# IDE/Editor specific
.vscode
.idea
.DS_Store

# Dependencies
node_modules
packages

# Build output
dist

# Logs and Office lock files (e.g. ~$design.xlsx)
*.log
~$*

# Exclude a specific path only
wwwroot/lib

# Exclude old Excel files but keep the latest one
*.xlsx
!design_latest.xlsx
```

### **Recommended Settings by Project Type**

Use the following examples as a starting point based on your project type.

**Folders of design documents (for NotebookLM)**

For folders made up mainly of Excel, Word and PowerPoint design documents and meeting minutes, enable OCR so that text inside images is captured too.
It is also a good idea to exclude the lock files Office creates while a file is open (such as `~$design.xlsx`).

```text
# Office lock files
~$*
# Exclude the contents of the old-versions folder, but keep the change history
old/*
!old/change_history.docx
```

Example:
```cmd
ProjectAnalyzer.Cli.exe "C:\docs\project-folder" "C:\docs\output" --enable-ocr --sanitize-html --no-codeblock
```

---

**Web Frontend (React / Vue / Next.js, etc.)**

```text
node_modules
.next
.nuxt
dist
build
.cache
coverage
```

Example command (for NotebookLM):
```cmd
ProjectAnalyzer.Cli.exe --sanitize-html --no-codeblock
```

---

**ASP.NET Core / Web Backend**

```text
bin
obj
.vs
wwwroot/lib
Migrations
```

Example command:
```cmd
ProjectAnalyzer.Cli.exe "C:\MyApp" "C:\MyApp\output"
```

---

**Python Project**

> **Note:** Since indentation is syntactically significant in Python, using `--remove-indent` may cause NotebookLM to misinterpret the code.

```text
__pycache__
.venv
venv
.pytest_cache
*.egg-info
dist
build
```

Example command:
```cmd
ProjectAnalyzer.Cli.exe --sanitize-html --no-codeblock
```

---

**Node.js / TypeScript Backend**

```text
node_modules
dist
build
coverage
.nyc_output
```

Example command:
```cmd
ProjectAnalyzer.Cli.exe --sanitize-html --no-codeblock --remove-indent
```

---

### **3. Running as a CLI Tool**

Execute one of the following commands depending on your environment.

If no arguments are provided, the current directory will be analyzed, and the results will be output to an `output` folder within the current directory.

**Options:**
* `--no-codeblock`: Omits Markdown code block backticks (\`\`\`) in the output files.
* `--sanitize-html`: Replaces tags like `<details>` with `＜details＞` to prevent HTML tags in the code from malfunctioning in tools like NotebookLM. Syntax in source code like `if (a < b)` is not affected.
* `--remove-indent`: Removes all leading indentation (spaces or tabs). Used to prevent misinterpretation of Markdown code blocks due to indentation (*Note: Be careful as this may break the structure of languages where indentation is meaningful, like Python*).
* `--per-file`: Outputs individual Markdown files for each analyzed file.
* `--enable-ocr`: Enables text extraction from images within Office files using OCR. For OneNote images, the OCR text OneNote itself stored is used regardless of this option; this option runs OCR only on images without it.
* `--max-size <MB>`: Sets the size threshold per output Markdown file, in MB (default: `4`). Both `--max-size 8` and `--max-size=8` are accepted. See "Splitting by size" below.

### **How Word tables are extracted**

Word tables are converted into Markdown table syntax so that the row and column relationships are preserved. Besides tables in the body, this covers **tables placed inside text boxes and shapes**, as well as tables inside content controls.

A **nested table** (a table within a table) cannot be expressed in Markdown table syntax, so it is emitted as follows.

* The cell keeps **only a reference**, written as `[Nested Table 1]`.
* The table itself is emitted as a standalone table **right after the outer table**, captioned `**[Nested Table 1]** (row 2, column 2)` to identify the cell it came from.
* Numbering is sequential within the document. Tables nested three or more levels deep follow the same rule.
* The output for a document without nested tables is unchanged.

**Example output:**

```text
| Feature ID | Name | Input fields |
| --- | --- | --- |
| F-001 | Order entry | Includes optional fields<br>[Nested Table 1] |

**[Nested Table 1]** (row 2, column 3)

| Field | Type | Required |
| --- | --- | --- |
| Order number | string | Yes |
| Order date | date | Yes |
```

> **Note:** Tables placed in headers and footers are not extracted at this time.

### **Reading OneNote Files**

OneNote files are read with [OfficeIMO.OneNote](https://github.com/EvotecIT/OfficeIMO). Neither a OneNote installation nor a Microsoft account sign-in is required.

| File | Content | Handling |
| --- | --- | --- |
| `.one` | One section (multiple pages) | Read |
| `.onepkg` | An export of a whole notebook | Read |
| `.onetoc2` | The notebook table of contents (no content) | Content is not extracted |

* **Each page is emitted as its own section.** The heading is always `###`, with the hierarchy joined by ` > `. A subpage is joined to its parent page title.
  * `.one`: `### Section > Page > Subpage` (the section name is the file name, as in OneNote itself)
  * `.onepkg`: `### Section group > Section > Page`
* **Only what the file itself contains is used.** The notebook name is recorded in neither `.one` nor `.onepkg`, so it is not part of the heading (the file name appears in the `##` heading).
* **In-page headings are shifted below the page heading.** Heading 1 becomes `####`, heading 2 `#####`, and heading 3 and beyond `######`. In-page headings do not split the output.
* **Bulleted and numbered lists, tables, links and formatting such as bold are converted to Markdown.** Nested bullets are expressed with indentation. OneNote tables have no distinct header row, so the first row of a table is emitted as the header.
* **Images are emitted in the `--- Embedded Image N ---` format.** The OCR text OneNote itself stored is used when present; otherwise OCR runs when `--enable-ocr` is given. Images inside tables appear as `[Image: OCR text]`.
* **Embedded files are shown by name only, as `[Attached File: file name]`.** Their content is not extracted.
* **Deleted pages (the OneNote_RecycleBin folder and the recycle bin inside a `.onepkg`), conflict copies left by sync, and page version history are not emitted.**
* **Password-protected sections cannot be read.** A `.one` file is skipped with a warning. In a `.onepkg`, only that section is skipped with a warning, and the output keeps the section heading followed by `[Skipped: The section is password-protected and cannot be read.]`. Note that exporting a protected section from OneNote as a standalone `.one` saves it without protection, so it is read as usual.

**Example output:**

```text
## Minutes.one

### Minutes > Weekly sync 12/1

#### Decisions

- Release date fixed on 12/20
  - Announcement on 12/15

### Minutes > Weekly sync 12/1 > Action items

| Owner | Task |
| --- | --- |
| Tanaka | Update the runbook |
```

A full notebook example (the source `.onepkg` and its converted output) is in [samples/onenote](samples/onenote/). You can download it and try it yourself.

> **Getting OneNote files:** Modern OneNote stores notebooks in OneDrive or SharePoint by default, so you may have no `.one` files at hand. Export the notebook in `.onepkg` format from OneNote via File → Export. For notebooks the desktop OneNote stores on your PC, point the tool at that folder and the `.one` files are read as they are.

### **Handling of unsupported files**

Files that cannot be read as text, such as PDFs and images, would leak mojibake into the output and pollute the context handed to the AI.
Such files are therefore **automatically excluded from content extraction**, and **their originals are copied to the output** instead.

| Type | Behavior |
| --- | --- |
| Source code and text | Content is extracted as before |
| Word (.docx / .docm), Excel (.xlsx / .xlsm / .xls), PowerPoint (.pptx), OneNote (.one / .onepkg) | Content is extracted by the dedicated readers |
| Anything else (PDF, images, archives, executables, ...) | Content is not extracted; the original is copied to `02_SkippedFiles/` |

* **Originals are copied into the `02_SkippedFiles/` folder, preserving the original directory structure.** Files sharing a name in different folders never collide, and they never mix with the generated Markdown.
  *(For example, `docs/spec.pdf` becomes `output/02_SkippedFiles/docs/spec.pdf`.)*
* **A copied PDF can be uploaded to an AI tool such as NotebookLM directly.** This tool does not turn a PDF into text, but the AI tool can read it if it supports the format.
* **The files still appear in the folder tree (`00_ProjectTree.md`).** The context also carries a one-line `[Skipped: unsupported binary file ...]` placeholder, so the AI knows the file exists but its content was not provided.
* **Detection uses both the extension and the content.** Beyond the known extensions (`.pdf`, `.png`, `.zip`, `.exe`, and so on), a file whose extension is inconclusive has its leading bytes sniffed and is treated as binary when they contain a NUL byte. UTF-16 and UTF-32 text with a BOM is treated as text even though it contains NUL bytes.
* **Legacy Office formats (`.doc`, `.ppt`) and RTF are treated as unsupported.** Their content is not extracted; only the original is copied.
* **Nothing is copied when file output is disabled (`outputToFile: false` for DLL usage).** The relative paths of the skipped files are available from `AnalyzerResult.SkippedFiles`.
* To exclude specific files from the analysis entirely, list them in `.projectanalyzerignore` as before.

### **Splitting by size**

When uploading the output to tools such as NotebookLM, you may hit the per-source limit.
To avoid this, files exceeding the threshold are split into several parts.

A file is split only when **both** of the following hold.

1. The rendered size exceeds the `--max-size` threshold.
2. The file has more than one section.

| Type | Split unit |
| --- | --- |
| Excel (.xlsx / .xlsm / .xls) | Sheet |
| PowerPoint (.pptx) | Slide |
| OneNote (.one / .onepkg) | Page |
| Word (.docx / .docm) | Top-level heading (H1) |
| Word (without heading styles), text and source code | Never split |

* **A section is never cut in half.** When a single sheet or slide exceeds the threshold on its own, it is emitted oversized rather than being cut. The threshold is therefore best-effort, not a guarantee.
* **Plain text and source code are never split.** Inferring a structure for them would mistake lines such as `### comment` in source code for headings.
* **Every part repeats the file name, the relative path and a `**Part:** 2/3` label as a shared header.** The `<details>` tag and the code block backticks are always opened and closed within the same part, so no file ever carries only an opening or only a closing tag.
* When combined with `--per-file`, split files are numbered as `Book.xlsx.1.md`, `Book.xlsx.2.md`, and so on. Files that are not split keep their original name, `Book.xlsx.md`.
* Unless the code block is omitted, the same content is emitted twice (inside `<details>` and inside the code block), so only half of the threshold is available for actual content. Combining `--no-codeblock` with splitting is recommended.

*   **A. Running from the EXE file (Windows)**

    Use the distributed `ProjectAnalyzer.Cli.exe`.

    ```cmd
    # Basic usage (analyzes the current directory)
    ProjectAnalyzer.Cli.exe

    # Omitting code block backticks
    ProjectAnalyzer.Cli.exe --no-codeblock

    # Omitting code blocks and removing indentation for AI tools
    ProjectAnalyzer.Cli.exe --no-codeblock --sanitize-html --remove-indent

    # Specifying paths
    ProjectAnalyzer.Cli.exe "[Path to project]" "[Path to output]"

    # Directly analyzing a GitHub repository
    ProjectAnalyzer.Cli.exe "https://github.com/username/repository.git"

    # For a private repository (pass the access token in the GITHUB_PAT environment variable)
    set GITHUB_PAT=<YOUR_TOKEN>
    ProjectAnalyzer.Cli.exe "https://github.com/username/repository.git"
    ```

*   **B. Running from Source Code (.NET SDK Environment / Cross-platform)**

    Open a terminal and run the following commands within the `ProjectAnalyzer.Cli` project directory.

    ```bash
    # Basic usage
    dotnet run

    # Omitting code block backticks
    dotnet run -- --no-codeblock

    # Omitting code blocks and removing indentation for AI tools
    dotnet run -- --no-codeblock --sanitize-html --remove-indent

    # Specifying paths
    dotnet run -- "[Path to project]" "[Path to output]"

    # Directly analyzing a GitHub repository
    dotnet run -- "https://github.com/username/repository.git"

    # For a private repository (pass the access token in the GITHUB_PAT environment variable)
    GITHUB_PAT=<YOUR_TOKEN> dotnet run -- "https://github.com/username/repository.git"
    ```

    **Path Specification Example:**

    ```bash
    dotnet run -- "C:\path\to\your\project" "C:\path\to\output"
    ```

### **Analyzing GitHub Repositories**

When you specify a URL starting with `https://github.com/`, the repository is cloned into a temporary folder, analyzed, and the temporary folder is deleted afterwards.

* **`git` is required on the machine that runs the analysis.** The clone uses the `git` installed where this tool runs (it must be on the PATH).
* **To select a branch**, pass the URL as GitHub shows it, such as `https://github.com/username/repository/tree/branch-name`.
* **For a private repository**, set your access token in the `GITHUB_PAT` environment variable.
  * Using a token requires **git 2.31 or later** (the token is passed to git through environment variables and is left neither in the command line nor in the cloned folder). With an older git, the tool reports this as an error before cloning.
  * Putting the token in the URL (`https://<YOUR_TOKEN>@github.com/...`) is not supported. A token on the command line is visible to other users on the same machine, so use the environment variable.
  * A **fine-grained personal access token** limited to reading the target repositories (Contents: Read-only) is recommended.
* When a repository needs authentication and no token is set, the clone fails immediately instead of waiting for input. A clone that does not finish within 10 minutes is aborted.

### **4. Integrating into Your Own Project (Using ProjectAnalyzer.Core)**

`ProjectAnalyzer.Core` is provided as a class library (DLL). By adding it to your project via NuGet, you can call and utilize the analyzer directly from your C# code.

**Basic Implementation Example (Outputting to files):**

```csharp
using ProjectAnalyzer.Core;

// 1. Load settings (specify target project path and output path)
var settings = SettingsLoader.Load("C:\\path\\to\\your\\project", "C:\\path\\to\\output");

// 2. Execute analysis
using var analyzer = new Analyzer(settings);
AnalyzerResult result = analyzer.Analyze(); // Result object is returned along with file output
```

**Advanced Implementation Example (Getting text in memory without file output):**

When integrating as a DLL, if you want to obtain only the analysis result string without triggering file I/O, and if you also do not need Markdown code blocks (\`\`\`), specify the flags in the arguments.

````csharp
using ProjectAnalyzer.Core;

// Set outputToFile: false to skip file output.
// Set omitCodeBlockTicks: true to omit Markdown ``` program code ``` blocks.
var settings = SettingsLoader.Load(
    projectPath: "C:\\path\\to\\your\\project",
    outputPath: "", // Can be empty if not outputting
    outputToFile: false,
    omitCodeBlockTicks: true,
    sanitizeHtmlTags: true,
    removeIndent: true,
    // Size threshold per output file, in bytes (default: 4MB).
    // Files above it are split at section boundaries.
    maxOutputSize: 8 * 1024 * 1024
);

using var analyzer = new Analyzer(settings);
AnalyzerResult result = analyzer.Analyze();

// The results can be used freely within your program
Console.WriteLine(result.ProjectTree); // String of the tree structure

foreach (var context in result.ProjectContexts)
{
    // String containing the content of each file (multiple elements if split)
    Console.WriteLine(context);
}
````

## **Output Results (When file output is enabled)**

After execution, the following files are generated in the specified output folder (`output` by default).

* `00_ProjectTree.md`: Shows the entire project folder structure in a tree format.
* `01_ProjectContext.md`: A Markdown file that combines the contents of all files in the project. Each file is listed with its relative path, and code blocks are displayed with syntax highlighting.
  *(Note: If the project file size is large, it will automatically be split into `01_ProjectContext_1.md`, `01_ProjectContext_2.md`, etc.)*
* When `--per-file` is specified, per-file Markdown is written under `01_ProjectContexts/`, preserving the original directory structure.
  *(Note: Files above the threshold are split into numbered parts such as `Book.xlsx.1.md`, `Book.xlsx.2.md`.)*
* `02_SkippedFiles/`: Holds copies of the originals of files whose content could not be extracted as text, such as PDFs and images, preserving the original directory structure. The folder is not created when there are no such files. See "Handling of unsupported files" for details.

## **Project Structure**

This tool is built on a simple architecture based on the separation of concerns principle, divided into core logic (Core) and a console app (Cli).

### **ProjectAnalyzer.Cli (Entry Point)**

* `Program.cs`: The entry point of the application. Parses command-line arguments and initiates the analysis process.

### **ProjectAnalyzer.Core (Core Logic)**

* `Analyzer.cs`: The orchestrator that manages the entire analysis process.
* `AnalyzerResult.cs`: A class that holds the analysis results (tree text and context text list).
* `AnalyzerSettings.cs`: Holds settings such as target path information, exclusion lists, and output control flags.
* `SettingsLoader.cs`: Reads the `.projectanalyzerignore` file, merges it with default settings, and generates the settings object.
* `IgnoreMatcher.cs`: Matches the ignore patterns of `.projectanalyzerignore` (wildcards, paths and negation).
* `TreeGenerator.cs`: Generates the folder structure tree for `00_ProjectTree.md`.
* `FileContentGenerator.cs`: Reads the contents of all files and generates the content for `01_ProjectContext.md`.
* `FileContentGenerator.OneNote.cs`: Converts OneNote files (.one / .onepkg) to Markdown, one section per page.
* `LanguageMapper.cs`: Maps file extensions to language identifiers used in Markdown syntax highlighting.
* `BinaryFileDetector.cs`: Detects files that cannot be read as text, such as PDFs and images.

## **Release Notes**

See [Releases](https://github.com/flying-YT/ProjectAnalyzer/releases) for the details of each version.

> [!IMPORTANT]
> **Key changes in v1.4.0**
> * **The OCR engine has changed.** OCR has moved from Tesseract to the **PP-OCRv6 small** model from [PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR), running on ONNX Runtime. Installing Tesseract on the OS and placing trained data (tessdata) are no longer required; Windows, Linux and macOS all work with the NuGet package alone. Recognition accuracy has also improved substantially for Japanese screenshots, small text and tables.
> * **The supported .NET versions are now .NET 8 and later.** .NET 6 and .NET 7 are no longer supported (both have reached end of support from Microsoft). To keep using .NET 6 / 7, use v1.3.2 or earlier.

## **License**

This project is released under the **MIT License**.

## **Acknowledgments**

* **ExcelDataReader** (MIT License)
* **DocumentFormat.OpenXml** (MIT License)
* **OfficeIMO** (MIT License) — OfficeIMO.OneNote / OfficeIMO.OneNote.Markdown
* **PaddleOCR / PP-OCRv6** (Apache License 2.0) *The OCR model is redistributed in the NuGet package
* **RapidOcrNet** (Apache License 2.0)
* **RapidOCR** (Apache License 2.0)
* **ONNX Runtime** (MIT License)
* **SkiaSharp** (MIT License)


---

If this tool helps you, a ⭐ **Star** on GitHub would be a great encouragement. Bug reports and feature requests are welcome in [Issues](https://github.com/flying-YT/ProjectAnalyzer/issues).
