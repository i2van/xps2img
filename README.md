# XPS to Images Converter

[![Build](https://github.com/i2van/xps2img/actions/workflows/build.yml/badge.svg)](https://github.com/i2van/xps2img/actions/workflows/build.yml)
[![Latest release](https://img.shields.io/github/downloads/i2van/xps2img/total.svg)](https://github.com/i2van/xps2img/releases/latest)
[![License](https://img.shields.io/badge/license-MIT-yellow)](https://opensource.org/licenses/MIT)

[XPS](http://en.wikipedia.org/wiki/XML_Paper_Specification "XML Paper Specification") document to set of images conversion utility for **Windows only**.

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
- Supports main [image formats](#image-type).
- Converts images to specified [size](#image-size) or [DPI](#image-dpi).
- Uses different [image pixel formats](#image-pixel-format).
- Processes [page numbers or page number intervals](#pages).
- Saves images named after [file name template](#image-prefix) to user specified [store path](#output-folder).
- [Crops](#crop-white-margins) or [fits](#crop-white-margins) images.
- Supports conversion [profiles](#profile).
- Speedups conversion by using multiple [document processors](#processors).
- Runs on [Windows](#system-requirements) only.

## System Requirements

- Windows 10 or later, x86, x64 or ARM64. Both [CLI](#command-line-options) and [GUI Frontend](#gui-frontend) are **Windows only**: they are built on WPF and Windows Forms.
- No .NET installation is required: executables are self-contained.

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

Document to process. Required.

### Output Folder

```text
[out-dir]
```

Output folder. Optional.

New document named folder will be created next to document by default.

### Profile

```text
-j, --profile=profile
```

Conversion profile. `default` by default.

One of:

- `default`
- `quality`

### After Conversion

```text
-w, --post-action=action
```

Action to execute after conversion succeeded.

One of:

- `donothing`
- `shutdown`
- `reboot`
- `sleep`
- `hibernate`
- `logoff`
- `exit`

> [!NOTE]
> If conversion fails on startup error message will be shown and no action executed. No action is executed if conversion is cancelled. Active only during conversion session.

### Pages

```text
-p, --pages=pages
```

Pages. All pages by default.

| Pages                    | Description |
|--------------------------|-------------|
| `1-`                     | all         |
| `1`                      | single      |
| `1*`                     | parity      |
| `1,3`                    | set         |
| `1-10` or `-10` or `10-` | range       |
| `2*,-3,5,7-9,15-`        | combined    |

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
> Specify [this option](#shorten-image-extension) to shorten image extension down to three characters.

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
> CCITT G3, CCITT G4 produce black and white images.

### Image Size

```text
-r, --required-size=size
```

Image width or height (greater or equal 10). DPI is ignored when specified.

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

| Crop   | Description        |
|--------|--------------------|
| `none` | no crop            |
| `crop` | crop white margins |
| `fit`  | fit content        |

### Cropped Margins

```text
-m, --page-crop-margin=margin
```

Cropped margins. `3x3` by default.

| Margins        | Example |
|----------------|---------|
| left and right | `20`    |
| top and bottom | `x10`   |
| both           | `20x10` |

### Crop White Threshold

```text
-l, --page-crop-threshold=threshold
```

Crop white color threshold. `normal` by default.

One of:

- `exact`
- `normal`
- `aggressive`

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

| Prefix                              | Example           |
|-------------------------------------|-------------------|
| none if omitted                     | `01.png`          |
| name of document if empty (`-i ""`) | `document-01.png` |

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

### Shorten Image Extension

```text
-n, --shorten-extension
```

Shorten image extension down to three characters.

### Processors Priority

```text
-c, --process-priority=priority
```

Document processors priority. `normal` by default.

One of:

- `idle`
- `belownormal`
- `normal`
- `abovenormal`
- `high`

### Processors Affinity

```text
-y, --cpu-affinity=affinity
```

CPUs process will be executed on. All by default.

| Affinity              | Description |
|-----------------------|-------------|
| `0-`                  | all         |
| `0`                   | single      |
| `1*`                  | parity      |
| `0,3`                 | set         |
| `1-7` or `-7` or `1-` | range       |
| `1*,-2,3-4,5-`        | combined    |

### Ignore Existing Images

```text
-k, --ignore-existing
```

Do not overwrite existing images.

> [!NOTE]
> Will be reset if any image related option is changed.

### Ignore Conversion Errors

```text
-g, --ignore-errors
```

Ignore conversion errors.

### Silent

```text
-s, --silent
```

Silent mode: shown no progress.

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

## GUI Frontend

- Serves as frontend for `xps2img` [command-line](#command-line-options) utility.
- Fully supports xps2img [CLI](#command-line-options)/[GUI](#gui-command-line-options) command-line.
- Supports [batch mode](#batch-mode).
- Allows to resume conversion via **Convert** drop-down menu **Resume** item (only if no [options](#command-line-options) were changed and/or [GUI options](#gui-command-line-options) were alerted).

  > [!NOTE]
  > Use Convert popup menu item to restart conversion regardless of resume status.

- Allows converted images removal via **Convert** drop-down menu **Delete Images** item.

- Post conversion [action](#after-conversion) support.

### GUI Command-line Options

#### Batch Mode

```text
-b, --batch
```

Starts GUI Frontend in batch mode.

Features:

- Application is started minimized.
- All [CLI options](#command-line-options) are supported except [test mode](#test-mode). [Silent](#silent) option has no effect.
- Settings file (`.x2i`) can be specified instead of the XPS file. Only batch, [clean](#clean) and [after conversion](#after-conversion) options can be used with it, and the last two can not be set in the file itself.
- Error messages are printed to parent process console or to redirected standard output (in UTF-8 if parent process has no console).
- If any option is invalid or there are unexpected arguments (for example, path with spaces is not quoted) nothing is converted or deleted.
- On success, error or cancel/close application returns corresponding [exit code](#exit-codes).
- Copy batch command-line via command-line panel drop-down menu **Copy UI Batch Command Line to Clipboard** item and use it in [batch](http://en.wikipedia.org/wiki/Windows_batch_file) script as is.

#### Image Prefix Includes Document Name

Use document name as image prefix, e.g. `DocumentName-01.png`

#### Image DPI Instead of Size

Use image DPI instead of size.

#### Processors

```text
--processors-number=number
```

Number of simultaneously running document processors. Number of logical CPUs by default.

One of:

- `auto`
- up to number of logical CPUs

### Preferences

#### Application Language

User interface language. Selected via the language name drop-down at the top-right corner of the Preferences dialog.

#### Interface

##### Auto Complete Filenames

Auto complete filenames in edit boxes. No by default.

##### Auto Save Parameters and Options

Auto save parameters and options on exit. Yes by default. If not set default parameters and options will be used next time.

##### Classic Look

Use application system look. No by default.

##### Flash When Completed

Flash application window when conversion is completed. Yes by default.

##### Show Elapsed Time and Statistics

Show last operation elapsed time and conversion statistics in application title. Yes by default.

##### Use Full Executable Path at Command Line

Use full executable path at command line. Yes by default.

#### Conversion

> [!NOTE]
> Resume is applicable only if no [parameters/options](#command-line-options) were changed and/or [GUI options](#gui-command-line-options) were/weren't alerted.

##### Always Resume

Always resume last conversion if applicable instead of starting new one. No by default.

##### Shorten Image Extension

Shorten image extension down to three characters. No by default.

##### Suggest Resume

Suggest resuming last conversion if applicable instead of starting new one. Yes by default.

#### Confirmations

##### Confirm After Conversion

Ask confirmation on after conversion action. Yes by default.

##### Confirm Delete

Ask confirmation on images deletion. Yes by default.

##### Confirm Exit

Ask confirmation on application exit if conversion is in progress. Yes by default. Never asked in [batch mode](#batch-mode).

##### Confirm Stop Conversion

Ask confirmation on conversion stop. No by default.

#### Updates

##### Check for Updates

Updates check interval. Monthly by default.

## Hints and Tips

### XPS Conversion

- PNG [Image Type](#image-type) provides best quality.
- [Image DPI](#image-dpi) and [Image Size](#image-size) are mutually exclusive; the latter has higher priority.
- Use [Image Pixel Format](#image-pixel-format) to specify image color depth.
- [First Page Index](#first-page-index) is the number of document body first page. Useful for images names synchronization with book page numbers.
- Document [Processors](#processors) speedup document processing up to number of CPUs times.
- If conversion could not be performed due to insufficient memory try to reduce [Processors](#processors)/[Image DPI](#image-dpi)/[Image Size](#image-size).
- [Ignore Existing Images](#ignore-existing-images) skips page conversion if image already exists.
- [Ignore Conversion Errors](#ignore-conversion-errors) makes conversion completed regardless of errors. Failed pages will be reported at the end.
- Use [Convert popup menu](#gui-frontend) to restart conversion regardless of resume status.
- All [CLI](#command-line-options)/[GUI](#gui-command-line-options) command-line options can be used with [GUI Frontend](#gui-frontend).

### XPS Printing

- Use any PDF reader for XPS printing.
- Always print to [XPS](http://en.wikipedia.org/wiki/XML_Paper_Specification "XML Paper Specification"). OXPS file format is not supported.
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
| 4    | [Pages](#pages) specified are out of document pages range.                            |
| 5    | Conversion was aborted by user.                                                       |

### Batch Script Usage Example

The following [batch](http://en.wikipedia.org/wiki/Windows_batch_file) script prints exit's code corresponding message.

```bat
@echo off
if %errorlevel% lss 0 echo Unknown exit code.
if %errorlevel% equ 0 echo Conversion succeeded.
if %errorlevel% equ 1 echo Invalid command-line arguments.
if %errorlevel% equ 2 echo No command-line arguments were specified. Help is displayed.
if %errorlevel% equ 3 echo Conversion failed.
if %errorlevel% equ 4 echo Pages specified are out of document pages range.
if %errorlevel% equ 5 echo Conversion was aborted by user.
if %errorlevel% geq 6 echo Unknown exit code.
```

## License

[MIT License](LICENSE.md)

## Credits

### Code

- [Flash Window in Taskbar via Win32 FlashWindowEx](http://pietschsoft.com/post/2009/01/27/csharp-flash-window-in-taskbar-via-win32-flashwindowex)
- [Inno Setup Extensions Knowledge Base (ISXKB)](http://vincenzo.net/isxkb)
- [SplitButton](http://wyday.com/splitbutton)

### Media

- [Icons & Icon Packs](http://iconspedia.com)
- [Magnific](https://www.magnific.com/icons)

### Tools

- [Inno Setup](http://jrsoftware.org/isdl.php)

### Special Thanks

- [Bohdan Trotsenko](http://trotsenko.com.ua)
