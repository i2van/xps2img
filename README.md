# XPS to Images Converter

**English** | [Українська](README.uk.md)

[![Build](https://github.com/i2van/xps2img/actions/workflows/build.yml/badge.svg)](https://github.com/i2van/xps2img/actions/workflows/build.yml)
[![Latest release](https://img.shields.io/github/downloads/i2van/xps2img/total.svg)](https://github.com/i2van/xps2img/releases/latest)
[![License](https://img.shields.io/badge/license-MIT-yellow)](https://opensource.org/licenses/MIT)

Utility for converting [XPS](http://en.wikipedia.org/wiki/XML_Paper_Specification "XML Paper Specification") documents to sets of images. **Windows only**.

- [Features](#features)
- [System Requirements](#system-requirements)
- [Command-line Options](#command-line-options)
- [GUI Frontend](#gui-frontend)
  - [GUI Command-line Options](#gui-command-line-options)
  - [Preferences](#preferences)
- [Hints and Tips](#hints-and-tips)
- [Exit Codes](#exit-codes)
- [License](#license)
- [Credits](#credits)

## Features

- Includes [CLI](#command-line-options) and [GUI Frontend](#gui-frontend) with full [command-line](#command-line-options) support.
- Supports both XPS and [OXPS](https://en.wikipedia.org/wiki/Open_XML_Paper_Specification "Open XML Paper Specification") documents.
- Supports main [image formats](#image-type).
- Converts images to the specified [size](#image-size) or [DPI](#image-dpi).
- Uses different [image pixel formats](#image-pixel-format).
- Processes [page numbers or page number intervals](#pages).
- Saves images named after the [file name template](#image-prefix) to a user-specified [store path](#output-folder).
- [Crops](#crop-white-margins) or [fits](#crop-white-margins) images.
- Supports conversion [profiles](#profile).
- Speeds up conversion by using multiple [document processors](#processors).
- Adjusts the [GUI Frontend](#gui-frontend) window size to the current display. Use the window menu **Restore** item or double-click the window title to correct the window size and center the window.
- Runs on [Windows](#system-requirements) only.

## System Requirements

- Windows 10 or later, x86, x64, or ARM64. Both [CLI](#command-line-options) and [GUI Frontend](#gui-frontend) are **Windows only**.
- No .NET installation is required: executables are self-contained. Keep the DLL files next to them.

## Command-line Options

### Usage

```text
xps2img src-file [out-dir] [options]
```

Mandatory arguments to long options are mandatory for short options too.

See also [exit codes](#exit-codes).

### XPS Document

```text
src-file
```

XPS or OXPS document to process. Required. The format is detected by the document content, not by the file extension.

### Output Folder

```text
[out-dir]
```

Output folder. Optional.

A new folder named after the document will be created next to it by default.

### Profile

```text
-j, --profile=profile
```

Conversion profile. `best` by default.

One of:

- `default`: plain rendering.
- `quality`: high-quality scaling of the document images.
- `best`: same as `quality`, but pages are rendered twice as large and scaled down to the requested size. Small text and thin lines are more accurate, though text might look lighter. Uses more memory: about two to three times as much for `A4` pages, and five to six times as much for very large pages like `A0`.

> [!NOTE]
> `best` gives the highest quality, but is slower and needs more memory. Use `quality` or `default` if the computer is short of resources.
>
> `best` is the same as `quality` above 300 DPI, or if there is not enough memory for the larger page.

### After Conversion

```text
-w, --post-action=action
```

Action to execute after a successful conversion.

One of:

- `donothing`
- `shutdown`
- `reboot`
- `sleep`
- `hibernate`
- `logoff`
- `exit`

> [!NOTE]
> If the conversion fails, an error message will be shown and no action will be executed. No action is executed if the conversion is cancelled. A conversion with [ignored errors](#ignore-conversion-errors) is considered successful. Active only during the conversion session.

### Pages

```text
-p, --pages=pages
```

Pages. All pages by default.

| Pages                    | Description              |
|--------------------------|--------------------------|
| `1-`                     | all                      |
| `1`                      | single                   |
| `1*`                     | parity                   |
| `3*`                     | each nth (3, 6, 9, etc.) |
| `1,3`                    | set                      |
| `1-10` or `-10` or `10-` | range                    |
| `2*,-3,5,7-9,15-`        | combined                 |

### Image Type

```text
-f, --file-type=type
```

Image type. `png` by default.

One of:

- `png`
- `jpeg`
- `tiff`
- `bmp`
- `gif`

> [!NOTE]
> Specify [this option](#shorten-image-extension) to shorten the image extension down to three characters.

### JPEG Quality

```text
-q, --jpeg-quality=quality
```

JPEG quality percentage (10-100). `85` by default.

### TIFF Compression

```text
-t, --tiff-compression=compression
```

TIFF compression method. `zip` by default.

One of:

- `none`
- `ccitt3`
- `ccitt4`
- `lzw`
- `rle`
- `zip`

> [!NOTE]
> CCITT G3 and CCITT G4 produce black-and-white images.

### Image Size

```text
-r, --required-size=size
```

Image width or height (greater than or equal to 10). DPI is ignored when specified.

| Size        | Example |
|-------------|---------|
| width only  | `2000`  |
| height only | `x1000` |

### Image DPI

```text
-d, --dpi=dpi
```

Image DPI (16-2350). `120` by default. Ignored when [image size](#image-size) is specified.

### Crop White Margins

```text
-o, --page-crop=crop
```

Crop white margins. `none` by default.

One of:

- `none`: keep the page as is.
- `crop`: cut off white margins. Content is not scaled, so the image might get smaller than the one the requested [size](#image-size) or [DPI](#image-dpi) would produce.
- `fit`: cut off white margins and scale the content to fit the image width, or the image height if the [image size](#image-size) is set by height, allowing for the [cropped margins](#cropped-margins).

> [!NOTE]
> [Cropped margins](#cropped-margins) are used by both `crop` and `fit`. They might be smaller if the content is close to the page edge.
>
> [Crop white threshold](#crop-white-threshold) is used by `crop` only. `fit` uses its own fixed threshold, so pale content at the page edges might be cut off.

### Cropped Margins

```text
-m, --page-crop-margin=margin
```

Cropped margins. `3x3` by default.

| Margins        | Example |
|----------------|---------|
| left and right | `10`    |
| top and bottom | `x10`   |
| both           | `20x10` |

### Crop White Threshold

```text
-l, --page-crop-threshold=threshold
```

Crop white color threshold. `normal` by default.

One of:

- `exact`: only pure white is treated as white.
- `normal`: light colors are treated as white too.
- `aggressive`: medium colors are treated as white too.

> [!NOTE]
> Pale content at the page edges might be cut off unless `exact` is used. Active only if [crop](#crop-white-margins) is `crop`.

### Image Pixel Format

```text
-v, --image-pixel-format=format
```

Image pixel format.

| Format     | Description                  |
|------------|------------------------------|
| `auto`     | auto                         |
| `bgr565`   | color, 16 bits, 6 bits green |
| `bgr555`   | color, 16 bits               |
| `palette8` | palette, 256 colors          |
| `palette4` | palette, 16 colors           |
| `palette2` | palette, 4 colors            |
| `palette1` | palette, 2 colors            |
| `gray32`   | gray, over 4 billion shades  |
| `gray16`   | gray, 65536 shades           |
| `gray8`    | gray, 256 shades             |
| `gray4`    | gray, 16 shades              |
| `gray2`    | gray, 4 shades               |

### Image Prefix

```text
-i, --image-name=name
```

Image name prefix. `<>:"/\|?*` characters are not allowed.

| Prefix                              | Example             |
|-------------------------------------|---------------------|
| none if omitted                     | `01.png`            |
| name of document if empty (`-i ""`) | `MyDocument-01.png` |

### First Page Index

```text
-a, --first-page-index=index
```

Document start page or desired and actual page numbers in any order. `1` by default.

| Index                  | Description                     |
|------------------------|---------------------------------|
| `5`                    | numeric                         |
| `"96 100"` or `96-100` | desired and actual page numbers |

### Preliminaries Prefix

```text
-x, --prelims-prefix=prefix
```

Preliminaries prefix. `<>:"/\|?*` characters are not allowed. `$` by default.

It cannot be empty if the document has pages before the [first page index](#first-page-index): images of different pages would have the same name.

### Shorten Image Extension

```text
-n, --shorten-extension
```

Shorten image extension down to three characters.

### Processors Priority

```text
-c, --process-priority=priority
```

Document processors priority. `auto` by default.

One of:

- `auto` (priority is left unchanged).
- `idle`
- `belownormal`
- `normal`
- `abovenormal`
- `high`

### Processors Affinity

```text
-y, --cpu-affinity=affinity
```

CPUs the process will be executed on. All by default.

| Affinity              | Description              |
|-----------------------|--------------------------|
| `0-`                  | all                      |
| `0`                   | single                   |
| `1*`                  | parity                   |
| `3*`                  | each nth (3, 6, 9, etc.) |
| `0,3`                 | set                      |
| `1-7` or `-7` or `1-` | range                    |
| `1*,-2,3-4,5-`        | combined                 |

> [!NOTE]
> CPUs are numbered from 0. A number or range end greater than the last CPU means the last CPU, e.g., `20` is CPU 7 if there are 8 CPUs. This does not apply to numbers before `*`.

### Ignore Existing Images

```text
-k, --ignore-existing
```

Do not overwrite existing images. An image is saved under its name only when it is complete, so images interrupted by a terminated conversion are converted again.

> [!NOTE]
> Will be reset if any image-related option other than [Profile](#profile) and [Shorten Image Extension](#shorten-image-extension) is changed.

### Ignore Conversion Errors

```text
-g, --ignore-errors
```

Ignore conversion errors.

### Silent

```text
-s, --silent
```

Silent mode: show no progress.

### Test Mode

```text
-e, --test
```

Test mode: write no files.

### Clean

```text
--clean
```

Clean: delete images.

Incomplete image files of all types (for example, `1.png.xps2img.tmp`) left in the output folder by a terminated conversion are deleted too.

## GUI Frontend

- Serves as a frontend for the `xps2img` [command-line](#command-line-options) utility.
- Fully supports xps2img [CLI](#command-line-options)/[GUI](#gui-command-line-options) command line.
- Supports [batch mode](#batch-mode).
- Allows resuming conversion via the **Convert** drop-down menu **Resume** item (if [applicable](#conversion)).
- Allows removing converted images via the **Convert** drop-down menu **Delete Images** item.
- Supports post-conversion [actions](#after-conversion).

> [!NOTE]
> Use the **Convert** popup menu item to restart the conversion regardless of resume status.

### GUI Command-line Options

#### Batch Mode

```text
-b, --batch
```

Starts the GUI Frontend in batch mode.

Features:

- The application is started minimized.
- All [CLI options](#command-line-options) are supported except [test mode](#test-mode). The [silent](#silent) option has no effect.
- A settings file (`.x2i`) can be specified instead of the XPS file. Only batch, [clean](#clean) and [after conversion](#after-conversion) options can be used with it, and the last two cannot be set in the file itself.
- Error messages are printed to the parent process console or to the redirected standard output (in UTF-8 if the parent process has no console).
- If any option is invalid or there are unexpected arguments (for example, a path with spaces is not quoted), nothing is converted or deleted.
- On success, error or cancel/close, the application returns the corresponding [exit code](#exit-codes).
- Copy the batch command line via the command-line panel drop-down menu **Copy UI Batch Command Line to Clipboard** item and use it in a [batch](http://en.wikipedia.org/wiki/Windows_batch_file) script as is.

#### Image Prefix Includes Document Name

Use the document name as the image prefix, e.g., `MyDocument-01.png`.

#### Image DPI Instead of Size

Use image DPI instead of size.

#### Processors

```text
--processors-number=number
```

Number of simultaneously running document processors. Number of logical CPUs selected in [Processors Affinity](#processors-affinity) by default.

One of:

- `auto`
- up to the number of logical CPUs.

### Preferences

Preferences, as well as parameters and options if [auto save](#auto-save-parameters-and-options) is on, are saved to the `xps2imgUI.settings` file on exit. Use the **Preferences** drop-down menu **Browse Configuration File** item to show it in Windows Explorer.

#### Application Language

User interface language. Selected via the language name drop-down at the top-right corner of the Preferences dialog.

#### Interface

##### Auto Complete Filenames

Auto complete filenames in edit boxes. Off by default.

##### Auto Save Parameters and Options

Auto save parameters and options on exit. On by default. If not set, default parameters and options will be used next time.

##### Classic Look

Use the system look for the application. Off by default.

##### Flash When Completed

Flash the application window when the conversion is completed. On by default.

##### Show Elapsed Time and Statistics

Show the elapsed time of the last operation and conversion statistics in the application title. On by default.

##### Use Full Executable Path at Command Line

Use the full executable path in the command line. On by default.

#### Conversion

> [!NOTE]
> Resume is applicable only if no [parameters/options](#command-line-options) and/or [GUI options](#gui-command-line-options) were changed, except for [Profile](#profile), [After Conversion](#after-conversion), [Processors](#processors), [Processors Priority](#processors-priority), [Ignore Existing Images](#ignore-existing-images) and [Ignore Conversion Errors](#ignore-conversion-errors).
>
> If [Profile](#profile) was changed, only the pages converted after resuming use the new profile, so image quality might differ between pages. To convert all pages with the new profile, turn off [Ignore Existing Images](#ignore-existing-images) and use the **Convert** popup menu item.

##### Always Resume

Always resume the last conversion, if applicable, instead of starting a new one. Off by default.

##### Shorten Image Extension

Shorten image extension down to three characters. Off by default. Turned on automatically if the command line or the loaded settings file has [this option](#shorten-image-extension) (except in batch mode).

##### Suggest Resume

Suggest resuming the last conversion, if applicable, instead of starting a new one. On by default.

#### Confirmations

##### Confirm After Conversion

Ask for confirmation before the after-conversion action. On by default.

##### Confirm Delete

Ask for confirmation before deleting images. On by default.

##### Confirm Exit

Ask for confirmation on application exit if a conversion is in progress. On by default. Never asked in [batch mode](#batch-mode).

##### Confirm Stop Conversion

Ask for confirmation before stopping a conversion. Off by default.

#### Updates

##### Check for Updates

Update check interval. Monthly by default.

## Hints and Tips

### XPS Conversion

- PNG [Image Type](#image-type) with `best` [Profile](#profile) provides the best quality.
- [Image DPI](#image-dpi) and [Image Size](#image-size) are mutually exclusive; the latter has higher priority.
- Use [Image Pixel Format](#image-pixel-format) to specify the image color depth.
- [First Page Index](#first-page-index) is the number of the first page of the document body. Useful for synchronizing image names with book page numbers.
- Document [Processors](#processors) speed up document processing by up to the number of CPUs.
- If conversion could not be performed due to insufficient memory, try to reduce [Processors](#processors)/[Image DPI](#image-dpi)/[Image Size](#image-size), or choose a lower quality [Profile](#profile). Changing Processors and/or Profile does not prevent [resuming](#conversion) the conversion.
- [Ignore Existing Images](#ignore-existing-images) skips page conversion if the image already exists.
- [Ignore Conversion Errors](#ignore-conversion-errors) lets the conversion complete regardless of errors. Failed pages will be reported at the end.
- Use the [Convert popup menu](#gui-frontend) to restart the conversion regardless of resume status.
- All [CLI](#command-line-options)/[GUI](#gui-command-line-options) command-line options can be used with the [GUI Frontend](#gui-frontend).

### XPS Printing

- Use any PDF reader for XPS printing.
- Both XPS and OXPS file formats are supported.
- Use the following XPS printer settings for better quality: in the print dialog select **Microsoft XPS Document Writer**, open **Properties** → **Advanced...**, and under **Document Options** set **Images** to **PNG - Lossless compression**.

### Image Processing

- Use [ImageMagick&copy;](http://imagemagick.org) for further image processing.

## Exit Codes

Returned by both [CLI](#command-line-options) and [GUI Frontend](#gui-frontend).

| Code | Description                                                                           |
|------|---------------------------------------------------------------------------------------|
| 0    | Conversion succeeded.                                                                 |
| 1    | Invalid [command-line](#command-line-options) arguments.                              |
| 2    | No [command-line](#command-line-options) arguments were specified. Help is displayed. |
| 3    | Conversion failed.                                                                    |
| 4    | Specified [pages](#pages) are out of the document page range.                         |
| 5    | Conversion was aborted by the user.                                                   |

### Batch Script Usage Example

The following [batch](http://en.wikipedia.org/wiki/Windows_batch_file) script prints the message corresponding to the exit code.

```bat
@echo off
if %errorlevel% lss 0 echo Unknown exit code.
if %errorlevel% equ 0 echo Conversion succeeded.
if %errorlevel% equ 1 echo Invalid command-line arguments.
if %errorlevel% equ 2 echo No command-line arguments were specified. Help is displayed.
if %errorlevel% equ 3 echo Conversion failed.
if %errorlevel% equ 4 echo Specified pages are out of the document page range.
if %errorlevel% equ 5 echo Conversion was aborted by the user.
if %errorlevel% geq 6 echo Unknown exit code.
```

## License

[MIT License](LICENSE.md)

## Credits

### Code

- [Flash Window in Taskbar via Win32 FlashWindowEx](http://pietschsoft.com/post/2009/01/27/csharp-flash-window-in-taskbar-via-win32-flashwindowex)
- [Inno Setup Extensions Knowledge Base (ISXKB)](http://vincenzo.net/isxkb)
- [SplitButton](http://wyday.com/splitbutton)

### Tools

- [Inno Setup](http://jrsoftware.org/isdl.php)

### Special Thanks

- [Bohdan Trotsenko](http://trotsenko.com.ua)
