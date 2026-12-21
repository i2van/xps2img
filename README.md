# XPS to Images Converter

[![Build](https://github.com/i2van/xps2img/actions/workflows/build.yml/badge.svg)](https://github.com/i2van/xps2img/actions/workflows/build.yml)

[XPS](http://en.wikipedia.org/wiki/XML_Paper_Specification "XML Paper Specification") document to set of images conversion utility for **Windows only**.

- [What's New](#whats-new)
- [Features](#features)
- [System Requirements](#system-requirements)
- [Command-line Options](#command-line-options)
- [GUI Frontend](#gui-frontend)
  - [GUI Command-line Options](#gui-command-line-options)
  - [Preferences](#preferences)
- [Hints and Tips](#hints-and-tips)
- [Exit Codes](#exit-codes)
- [Revision History](#revision-history)
- [License](#license)
- [Credits](#credits)

## What's New

```text
6.1.0.0     2020/??/??

[*] Installer.
[*] Bugfixes.
```

[View Revision History](#revision-history)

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

- Windows 10 or later, x64. Both [CLI](#command-line-options) and [GUI Frontend](#gui-frontend) are **Windows only**: they are built on WPF and Windows Forms.
- No .NET installation is required: executables are self-contained.

## Command-line Options

### Usage

```text
xps2img src-file [out-dir] [options]
```

Mandatory arguments to long options are mandatory for short options too.

See also [exit codes](#exit-codes).

### XPS Document

`src-file`

Document to process. Required.

### Output Folder

`[out-dir]`

Output folder. Optional.

New document named folder will be created next to document by default.

### Profile

`-j, --profile=profile`

Conversion profile. `default` by default.

One of:

- `default`
- `quality`

### After Conversion

`-w, --post-action=action`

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
> If conversion fails on startup error message will be shown and no action executed. Active only during conversion session.

### Pages

`-p, --pages=pages`

Pages. All pages by default.

| Pages                      | Description |
|----------------------------|-------------|
| `1-`                       | all         |
| `1`                        | single      |
| `1*`                       | parity      |
| `1,3`                      | set         |
| `1-10` or `-10` or `10-`   | range       |
| `2*,-3,5,7-9,15-`          | combined    |

### Image Type

`-f, --file-type=type`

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

`-q, --jpeg-quality=quality`

JPEG quality percentage (10-100). `85` by default.

### TIFF Compression

`-t, --tiff-compression=compression`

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

`-r, --required-size=size`

Image width or height (greater or equal 10). DPI is ignored when specified.

| Size          | Example |
|---------------|---------|
| width only    | `2000`  |
| height only   | `x1000` |

### Image DPI

`-d, --dpi=dpi`

Image DPI (16-2350). `120` by default. Ignored when [image size](#image-size) is specified.

### Crop White Margins

`-o, --page-crop=crop`

Crop white margins. `none` by default.

| Crop   | Description        |
|--------|--------------------|
| `none` | no crop            |
| `crop` | crop white margins |
| `fit`  | fit content        |

### Cropped Margins

`-m, --page-crop-margin=margin`

Cropped margins. `3x3` by default.

| Margins        | Example |
|----------------|---------|
| left and right | `20`    |
| top and bottom | `x10`   |
| both           | `20x10` |

### Crop White Threshold

`-l, --page-crop-threshold=threshold`

Crop white color threshold. `normal` by default.

One of:

- `exact`
- `normal`
- `aggressive`

### Image Pixel Format

`-v, --image-pixel-format=format`

Image pixel format.

| Format     | Description                    |
|------------|--------------------------------|
| `auto`     | auto                           |
| `bgr565`   | color, 16 bits, 6 bits green   |
| `bgr555`   | color, 16 bits                 |
| `palette8` | palette, 256 colors            |
| `palette4` | palette, 16 colors             |
| `palette2` | palette, 4 colors              |
| `palette1` | palette, 2 colors              |
| `gray32`   | gray, over 4 billion shades    |
| `gray16`   | gray, 65536 shades             |
| `gray8`    | gray, 256 shades               |
| `gray4`    | gray, 16 shades                |
| `gray2`    | gray, 4 shades                 |

### Image Prefix

`-i, --image-name=name`

Image name prefix. `<>:"/\|?*` characters are not allowed.

| Prefix                             | Example           |
|------------------------------------|-------------------|
| none if omitted                    | `01.png`          |
| name of document if empty (`-i ""`) | `document-01.png` |

### First Page Index

`-a, --first-page-index=index`

Document start page or desired and actual page numbers in any order. `1` by default.

| Index                   | Description                      |
|-------------------------|----------------------------------|
| `5`                     | numeric                          |
| `"96 100"` or `96-100`  | desired and actual page numbers  |

### Preliminaries Prefix

`-x, --prelims-prefix=prefix`

Preliminaries prefix. `<>:"/\|?*` characters are not allowed. `$` by default.

### Shorten Image Extension

`-n, --shorten-extension`

Shorten image extension down to three characters.

### Processors Priority

`-c, --process-priority=priority`

Document processors priority. `normal` by default.

One of:

- `idle`
- `belownormal`
- `normal`
- `abovenormal`
- `high`

### Processors Affinity

`-y, --cpu-affinity=affinity`

CPUs process will be executed on. All by default.

| Affinity                 | Description |
|--------------------------|-------------|
| `0-`                     | all         |
| `0`                      | single      |
| `1*`                     | parity      |
| `0,3`                    | set         |
| `1-7` or `-7` or `1-`    | range       |
| `1*,-2,3-4,5-`           | combined    |

### Ignore Existing Images

`-k, --ignore-existing`

Do not overwrite existing images.

> [!NOTE]
> Will be reset if any image related option is changed.

### Ignore Conversion Errors

`-g, --ignore-errors`

Ignore conversion errors.

### Silent

`-s, --silent`

Silent mode: shown no progress.

### Test Mode

`-e, --test`

Test mode: write no files.

### Clean

`--clean`

Clean: delete images.

## GUI Frontend

- Serves as frontend for `xps2img` [command-line](#command-line-options) utility.
- Fully supports xps2img [CLI](#command-line-options)/[GUI](#gui-command-line-options) command-line.
- Supports [batch mode](#batch-mode).
- Allows to resume conversion (only if no [options](#command-line-options) were changed and/or [GUI options](#gui-command-line-options) were alerted):

  ![Resume Conversion](Help/Files/img/Xps2ImgUI-Convert-Resume.png "Resume Conversion")

  > [!NOTE]
  > Use Convert popup menu item to restart conversion regardless of resume status.

- Allows converted images removal:

  ![Delete Converted Images](Help/Files/img/Xps2ImgUI-Convert-Delete.png "Delete Converted Images")

- Post conversion [action](#after-conversion) support.

### GUI Command-line Options

#### Batch Mode

`-b, --batch`

Starts GUI Frontend in batch mode.

Features:

- Application is started minimized.
- All [CLI options](#command-line-options) are supported.
- Error messages are printed to parent process console.
- On success, error or cancel/close application returns corresponding [exit code](#exit-codes).
- Copy and use batch command-line in [batch](http://en.wikipedia.org/wiki/Windows_batch_file) script as is:

  ![Copy UI Batch Command Line To Clipboard](Help/Files/img/Xps2ImgUI-Copy-Batch.png "Copy UI Batch Command Line To Clipboard")

#### Image Prefix Includes Document Name

Use document name as image prefix, e.g. `DocumentName-01.png`

#### Image DPI Instead of Size

Use image DPI instead of size.

#### Processors

`--processors-number=number`

Number of simultaneously running document processors. Number of logical CPUs by default.

One of:

- `auto`
- up to number of logical CPUs

### Preferences

#### Application Language

User interface language.

![Application Language](Help/Files/img/Xps2ImgUI-Preferences-Language.png "Application Language")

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

Ask confirmation on application exit if conversion is in progress. Yes by default.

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

- Use [Foxit Reader](http://foxitsoftware.com/pdf-reader/) for XPS printing.
- Always print to [XPS](http://en.wikipedia.org/wiki/XML_Paper_Specification "XML Paper Specification"). OXPS file format is not supported. More about handling it can be found [here](http://support.microsoft.com/en-us/help/2732059/you-cannot-open-an-oxps-file-in-windows-7-or-in-windows-server-2008-r2).
- Use the following XPS printer settings for better quality:

  **Step 1**

  ![Printer Setup Step #1](Help/Files/img/PrintSetup1.png "Printer Setup Step #1")

  **Step 2**

  ![Printer Setup Step #2](Help/Files/img/PrintSetup2.png "Printer Setup Step #2")

  **Step 3**

  ![Printer Setup Step #3](Help/Files/img/PrintSetup3.png "Printer Setup Step #3")

### Image Processing

- Use [ImageMagick&copy;](http://imagemagick.org) for further image processing.

## Exit Codes

Returned by both [CLI](#command-line-options) and [GUI Frontend](#gui-frontend).

| Code | Description                                                                  |
|------|------------------------------------------------------------------------------|
| 0    | Conversion succeeded.                                                        |
| 1    | Invalid [command-line](#command-line-options) arguments.                     |
| 2    | No [command-line](#command-line-options) arguments were specified. Help is displayed. |
| 3    | Conversion failed.                                                           |
| 4    | [Pages](#pages) specified are out of document pages range.                   |
| 5    | Conversion was aborted by user.                                              |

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

## Revision History

```text
6.1.0.0     2020/??/??

[*] Installer.
[*] Bugfixes.

6.0.0.0     2019/12/30

[!] .NET Framework 4.5 is required.
[!] Windows 2000/XP/2003 are no longer supported.
[+] New Profile (-j, --profile=profile) option.
[+] New Image Pixel Format (-v, --image-pixel-format=format) option.
[*] Bugfixes.

5.0.0.0     2018/08/07

[+] New Crop White Margins (-o, --page-crop=crop) option.
[+] New Crop White Threshold (-l, --page-crop-threshold=threshold) option.
[+] New Cropped Margins (-m, --page-crop-margin=margin) option.
[*] UI improvements.
[*] Bugfixes.

4.1.0.0     2017/09/17

[*] UI improvements.
[*] Bugfixes.

4.0.0.0     2016/10/18

[+] Ukrainian localization.
[*] UI improvements.
[*] Bugfixes.

3.29.0.0    2014/08/08

[*] UI improvements.
[*] Microsoft .NET Framework 4+ support.
[*] Installer update.

3.28.0.0    2014/01/01

[+] New UI option: Ignore Existing Images.
[+] New UI option: Ignore Conversion Errors.
[+] New Ignore Existing Images (-k, --ignore-existing) option.
[+] New Ignore Conversion Errors (-g, --ignore-errors) option.

3.27.0.0    2013/05/09

[*] Minor fixes.

3.26.0.0    2013/03/09

[*] Display page number on conversion error.

3.25.0.0    2013/02/17

[+] New First Page Index (-a, --first-page-index=index) option.
[+] Options context-sensitive help.
[*] Browse for folder: file names with comma support.

3.24.0.0    2013/02/09

[*] UI improvements.

3.23.0.0    2013/02/01

[*] Keyboard handling improvement.
[*] Installer update.
[*] Minor fixes.

3.22.0.0    2013/01/01

[+] After conversion user confirmation dialog.
[+] New Confirm After Conversion preference.
[*] Minor fixes.

3.21.0.0    2012/12/16

[+] New UI option: Processors Affinity.
[+] New After Conversion (-w, --post-action=action) option.
[+] New Processors Affinity (-y, --cpu-affinity=affinity) option.
[+] New Processors Priority (-c, --process-priority=priority) option.
[*] UI improvements.
[*] Minor fixes.

3.20.0.0    2012/10/27

[+] Copy XPS Document Path To Clipboard command.
[*] Minor fixes.

3.19.0.0    2012/10/20

[+] Browse Images Folder command.
[*] Minor fixes.

3.18.0.0    2012/10/13

[*] Installer improvements.
[*] Minor fixes.

3.17.0.0    2012/09/26

[+] DPI can be selected from list.
[+] Edited values can be reset via popup menu.
[*] Stop is no longer available during image deletion.

3.16.0.0    2012/09/16

[*] Shutdown related fixes.

3.15.0.0    2012/09/04

[+] GUI Frontend batch mode.
[+] New Shorten Image Extension (-n, --shorten-extension) option.
[*] Minor fixes.

3.14.0.0    2012/08/16

[*] Installer improvements.
[*] Minor fixes.

3.13.0.0    2012/08/05

[+] Statistics at application title.
[*] Installer improvements.
[*] Minor fixes.

3.12.0.0    2012/07/30

[+] Update manager.
[+] New After Conversion (-w, --post-action=action) option.
[*] UI improvements; Windows Vista+ task dialog utilization.
[*] Non-privileged/portable installation support.
[*] Minor fixes.

3.11.0.0    2012/06/03

[+] New Auto Complete Filenames preference.
[*] Minor fixes.

3.10.0.0    2012/02/25

[!] Improved large DPI/Image Size handling.
[+] New Auto Save Parameters and Options preference.
[*] Settings will not be written if unchanged.
[*] Setup checks for running applications.
[*] Minor fixes.

3.9.0.0     2012/02/19

[*] Bugfixes.

3.8.0.0     2012/02/12

[+] Ability to shutdown PC when conversion completed.
[*] UI simplification.

3.7.0.0     2012/02/04

[*] Minor fixes.

3.6.1.0     2012/01/02

[+] New Flash When Completed preference.
[*] Minor fixes.

3.6.0.0     2011/12/24

[+] New Always Resume preference.
[*] Conversion total progress is shown on resume.
[*] Eastern languages handling improved.
[*] Bugfixes.

3.5.0.0     2011/12/18

[+] Conversion can be resumed.
[+] Preferences.
[*] Bugfixes.

3.4.0.0     2011/11/27

[+] Converted images cleanup operation.

3.3.0.0     2011/11/16

[*] Conversion cancellation handling improvements.
[*] Credits help topic update.

3.2.0.0     2011/11/13

[+] Terminate launched xps2img processes if application terminated unexpectedly.
[*] Credits help topic update.

3.1.0.0     2011/11/07

[*] Bugfixes.
[+] Exit Codes help topic.

3.0.0.0     2011/11/01

[!] Document processing speedup by using multiple processors.
[+] Hints&Tips help topic.
[*] Bugfixes.

2.1.0.0     2011/09/17

[+] User settings.
[*] Minor changes.

2.0.0.0     2011/09/04

[+] GUI Frontend.
[+] User Manual.
[+] Installable and portable versions.
[*] Minor changes.

1.3.1.0     2011/07/31

[+] New First Page Index (-a, --first-page-index=index) option.
[+] New Preliminaries Prefix (-x, --prelims-prefix=prefix) option.
[*] Text fixes.

1.3.0.0     2010/12/26

[!] Fixed memory leaks.
[+] Increased DPI to 1500.
[-] Memory control option (-m) was removed.

1.2.0.0     2010/04/13

[+] Converter memory limit for PC with less than 2Gb of RAM.
[+] Test mode - no files will be written if enabled.
[+] CommandLine Library: Optional arguments support.

1.1.1.0     2010/03/19

[*] Refactoring.
[*] Texts cleanup.

1.1.0.0     2010/03/17

[+] New Image Size (-r, --required-size=size) option.
[*] Refactoring.

1.0.0.0     2010/03/16

Initial release.
```

## License

[GNU Lesser General Public License v3.0](https://www.gnu.org/licenses/lgpl-3.0.html)

## Credits

### Code

- [Extract icons from EXE or DLL files](http://codeproject.com/KB/cs/IconExtractor.aspx)
- [Flash Window in Taskbar via Win32 FlashWindowEx](http://pietschsoft.com/post/2009/01/27/csharp-flash-window-in-taskbar-via-win32-flashwindowex)
- [GNU Getopt .NET](https://github.com/lduchosal/gnugetopt)
- [Inno Setup Extensions Knowledge Base (ISXKB)](http://vincenzo.net/isxkb)
- [SplitButton](http://wyday.com/splitbutton)

### Media

- [Icons & Icon Packs](http://iconspedia.com)
- [Icon Search Engine | Iconfinder](http://iconfinder.com)

### Tools

- [7-Zip](http://7-zip.org)
- [HTML Help Workshop](http://msdn.microsoft.com/en-us/library/windows/desktop/ms669985(v=vs.85).aspx)
- [IcoFX 1.6.4](http://filehippo.com/download_icofx/6890)
- [Inno Setup](http://jrsoftware.org/isdl.php)
- [node.js](http://nodejs.org/)
- [Paint.NET](http://getpaint.net/download.html)
- [XnView](http://xnview.com/en/downloadwin32.html)

### Special Thanks

- [Bohdan Trotsenko](http://trotsenko.com.ua)
