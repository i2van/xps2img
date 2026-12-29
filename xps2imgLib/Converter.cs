using System;
using System.IO;
using System.IO.Packaging;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Xps.Packaging;

using Xps2ImgLib.Oxps;
using Xps2ImgLib.Utils;
using Xps2ImgLib.Utils.Disposables;

namespace Xps2ImgLib;

public sealed partial class Converter : IDisposable
{
    private readonly Func<bool>? _cancelConversionFunc;
    private readonly IMediator _mediator;

    // ReSharper disable once MemberCanBePrivate.Global
    public string XpsFileName { get; }

    public State ConverterState { get; }

    // Set by Convert.
    public Parameters ConverterParameters { get; private set; } = null!;

    private void CheckIfCancelled()
    {
        if (_cancelConversionFunc?.Invoke() == true)
        {
            throw new ConversionCancelledException();
        }

        CheckIfDisposed();
    }

    // Converter might be disposed by the callback.
    private void CheckIfDisposed()
    {
        if (_disposed)
        {
            throw new ConversionCancelledException();
        }
    }

    private Converter(string xpsFileName, Func<bool>? cancelConversionFunc, bool useWorkerThread)
    {
        if (string.IsNullOrEmpty(xpsFileName))
        {
            throw new ArgumentNullException(nameof(xpsFileName));
        }

        XpsFileName = xpsFileName;
        ConverterState = new State();

        _cancelConversionFunc = cancelConversionFunc;

        _mediator = useWorkerThread ? (IMediator)new MediatorThread() : new Mediator();

        try
        {
            _mediator.Init(OpenDocument, CloseDocument);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public int PageCount { get; private set; }

    private XpsDocument? _xpsDocument;
    private Package? _xpsPackage;

    // ReSharper disable once IdentifierTypo
    private OxpsPaginator? _oxpsPaginator;

    // Set by OpenDocument, which constructor runs via mediator.
    // ReSharper disable once IdentifierTypo
    private DocumentPaginator _documentPaginator = null!;

    public static Converter Create(string xpsFileName, Func<bool>? cancelConversionFunc = null, bool useWorkerThread = true) =>
        new Converter(xpsFileName, cancelConversionFunc, useWorkerThread);

    private void OpenDocument()
    {
        _oxpsPaginator = OxpsPaginator.TryOpen(XpsFileName);

        if (_oxpsPaginator is null)
        {
            _xpsDocument = new XpsDocument(XpsFileName, FileAccess.Read);
            _xpsPackage  = Package.Open(XpsFileName, FileMode.Open, FileAccess.Read, FileShare.Read);
        }

        _documentPaginator = _oxpsPaginator
                             ?? (DocumentPaginator?)XpsPaginator.TryCreate(_xpsDocument!, _xpsPackage!)
                             ?? new FixedDocumentSequence().DocumentPaginator;

        PageCount = _documentPaginator.PageCount;
    }

    private static void FixDocumentMemoryLeak() =>
        Dispatcher.CurrentDispatcher.UpdateLayout();

    private void CloseDocument()
    {
        try
        {
            if (_xpsDocument is not null || _oxpsPaginator is not null)
            {
                FixDocumentMemoryLeak();
                _xpsDocument?.Close();
                _xpsPackage?.Close();
                _oxpsPaginator?.Dispose();
            }
        }
        catch
        {
            // Ignored.
        }
    }

    // ReSharper disable EventNeverSubscribedTo.Global
    public event EventHandler<ProgressEventArgs>? OnProgress;
    public event EventHandler<ErrorEventArgs>? OnError;
    // ReSharper restore EventNeverSubscribedTo.Global

    private void FireOnProgress(string fileName)
    {
        ConverterState.ActivePageIndex++;

        _mediator.FireOnProgress(new ProgressEventArgs(fileName, ConverterState));

        CheckIfDisposed();
    }

    private volatile bool _isConverting;

    // Pages of the failed conversions are not counted.
    private int _convertedPages;

    public void Convert(Parameters parameters)
    {
        // Might be called by event handler.
        if (Interlocked.Exchange(ref _isConverting, true))
        {
            throw new InvalidOperationException();
        }

        try
        {
            // Previous conversion might be finished by disposing the converter, so should be checked after it.
            if (_disposed)
            {
                throw new ObjectDisposedException(null, Resources.Strings.DocumentIsClosed);
            }

            _mediator.Convert(
                () => ConvertInternal(parameters),
                args => OnProgress?.Invoke(this, args),
                args => OnError?.Invoke(this, args)
            );
        }
        finally
        {
            _isConverting = false;
        }
    }

    // ReSharper disable once MemberCanBePrivate.Global
    public static string GetOutputDirFor(string? xpsFileName, string? outputDir, bool create = false)
    {
        // Unicode whitespace is a valid path: falling back to another folder might delete wrong images on clean.
        if (string.IsNullOrEmpty(outputDir))
        {
            if (string.IsNullOrEmpty(xpsFileName))
            {
                return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            }

            outputDir = Path.Combine(Path.GetDirectoryName(xpsFileName)!, Path.GetFileNameWithoutExtension(xpsFileName));
        }

        outputDir = outputDir
                        .Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar)
                        .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                        + Path.DirectorySeparatorChar;

        if (create)
        {
            Directory.CreateDirectory(outputDir);
        }

        return outputDir;
    }

    private void ConvertInternal(Parameters parameters)
    {
        using (new DisposableAction(() => _mediator.RequestStop()))
        {
            ConverterParameters = parameters;
            ConverterState.ActivePageIndex = _convertedPages;

            CheckIfCancelled();

            if (parameters.BaseImageName is null)
            {
                parameters.BaseImageName = Path.GetFileNameWithoutExtension(XpsFileName) + '-';
            }

            CheckPrelimsPrefix(parameters);

            var outputDir = parameters.OutputDir = GetOutputDirFor(XpsFileName, parameters.OutputDir, parameters is { Test: false, Clean: false });

            if (!ConverterState.HasPageCount)
            {
                ConverterState.SetLastAndTotalPages(parameters.EndPage, PageCount);
            }

            if (parameters.Clean && !Directory.Exists(outputDir))
            {
                return;
            }

            var numberFormat = PageCount.GetNumberFormat();

            for (var docPageNumber = parameters.StartPage; docPageNumber <= parameters.EndPage; docPageNumber++)
            {
                CheckIfCancelled();

                ConverterState.ActivePage = docPageNumber;

                ProcessPage(parameters, outputDir, docPageNumber, numberFormat);
            }

            PostClean(parameters, outputDir);

            _convertedPages = ConverterState.ActivePageIndex;
        }
    }

    // Numbers of both the preliminaries and the document body start from 1. Whole document is checked, as its pages might be converted by several processes.
    private void CheckPrelimsPrefix(Parameters parameters)
    {
        if (!parameters.Clean && string.IsNullOrEmpty(parameters.PrelimsPrefix) && parameters.FirstPageIndex > 1 && parameters.FirstPageIndex <= PageCount)
        {
            throw new ConversionFailedException(Resources.Strings.PrelimsPrefixIsEmpty);
        }
    }

    private void ProcessPage(Parameters parameters, string activeDir, int docPageNumber, string numberFormat)
    {
        var pageIndex = docPageNumber - parameters.FirstPageIndex + 1;

        var isContent = pageIndex <= 0;
        if (isContent)
        {
            pageIndex = -(pageIndex + parameters.FirstPageIndex - 1);
        }

        var pageIndexFormatted = new StringBuilder(16).AppendFormat(numberFormat, pageIndex);

        if (isContent)
        {
            pageIndexFormatted.Remove(0, 1);
            pageIndexFormatted.Insert(0, parameters.PrelimsPrefix);
        }

        var fileName = Path.Combine(activeDir, parameters.BaseImageName + pageIndexFormatted);

        if (parameters.Clean)
        {
            DeleteImage(parameters, fileName, FireOnProgress);
            return;
        }

        try
        {
            // Render page.
            ImageWriter.Write(fileName, new PageRenderer(_documentPaginator, docPageNumber - 1, parameters, RenderPageToBitmap, FireOnProgress, CheckIfCancelled));
        }
        catch (ConversionCancelledException)
        {
            // Conversion is never cancelled while image is being written, so existing image is intact.
            throw;
        }
        catch(Exception ex)
        {
            if (!parameters.IgnoreErrors)
            {
                throw;
            }

            _mediator.FireOnError(new ErrorEventArgs(ex));

            CheckIfDisposed();
        }
    }

    private static void DeleteImage(Parameters parameters, string fileName, Action<string> progressCallback)
    {
        var fullFileName = fileName + ImageWriter.GetImageExtension(parameters.ImageType, parameters.ShortenExtension);

        if (!parameters.Test)
        {
            File.Delete(fullFileName);
        }

        progressCallback(fullFileName);
    }

    private static void PostClean(Parameters parameters, string activeDir)
    {
        if (!parameters.Clean || parameters.Test)
        {
            return;
        }

        ImageWriter.DeleteTempFiles(activeDir);

        // ReSharper disable once EmptyGeneralCatchClause
        try
        {
            const string thumbsFileName = "thumbs.db";

            // Thumbnails are deleted only along with the folder.
            if (Directory.EnumerateFileSystemEntries(activeDir).All(static entry => thumbsFileName.Equals(Path.GetFileName(entry), StringComparison.OrdinalIgnoreCase)))
            {
                File.Delete(Path.Combine(activeDir, thumbsFileName));
                Directory.Delete(activeDir);
            }
        }
        catch
        {
        }
    }

    private void SetVisualProperties(Visual visual)
    {
        var xpsRenderOptions = ConverterParameters.XpsRenderOptions;

        if (xpsRenderOptions is null)
        {
            return;
        }

        if (xpsRenderOptions.HighQualityBitmapScalingMode)
        {
            RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        }

        if (xpsRenderOptions.AnimatedTextHintingMode)
        {
            visual.SetTextHintingMode(TextHintingMode.Animated);
        }

        if (xpsRenderOptions.ClearTypeTextRenderingMode)
        {
            visual.SetTextRenderingMode(TextRenderingMode.ClearType);
        }
    }

    private void RenderPageToBitmapOnce(DocumentPage page, RenderTargetBitmap bitmap)
    {
        var visual = page.Visual;

        SetVisualProperties(visual);

        bitmap.Render(visual);

        // Memory leak fix.
        // http://social.msdn.microsoft.com/Forums/en/wpf/thread/c6511918-17f6-42be-ac4c-459eeac676fd
        ((FixedPage)visual).UpdateLayout();
    }

    // Is not inlined to have no references to the bitmap left in the caller.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private RenderTargetBitmap RenderPageToBitmapOnce(DocumentPage page, Func<RenderTargetBitmap> renderTargetBitmapFactory, bool checkFreeMemory)
    {
        var bitmap = renderTargetBitmapFactory();

        if (checkFreeMemory)
        {
            CheckFreeMemory(page, bitmap);
        }

        RenderPageToBitmapOnce(page, bitmap);

        return bitmap;
    }

    private RenderTargetBitmap RenderPageToBitmap(DocumentPage page, Func<RenderTargetBitmap> renderTargetBitmapFactory)
    {
        var triesCount = 0;
        var isMemoryReleased = false;

        while (true)
        {
            try
            {
                return RenderPageToBitmapOnce(page, renderTargetBitmapFactory, isMemoryReleased);
            }
            catch (OutOfMemoryException)
            {
                CheckIfCancelled();

                ReleaseBitmaps();

                if (!isMemoryReleased)
                {
                    isMemoryReleased = true;
                    continue;
                }

                if (ConverterParameters.ConverterOutOfMemoryStrategy is not { } outOfMemoryStrategy || ++triesCount >= outOfMemoryStrategy.Tries)
                {
                    throw;
                }

                Thread.Sleep(outOfMemoryStrategy.SleepInterval);
            }
        }
    }

    // Bitmaps can't be disposed and garbage collector is not aware of their size.
    private void ReleaseBitmaps()
    {
        _supersampledBitmapsSize = 0;

        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    private static long GetSize(BitmapSource bitmap) =>
        (long)bitmap.PixelWidth * bitmap.PixelHeight * bitmap.Format.BitsPerPixel / 8;

    // WPF silently skips parts of the page if there is not enough memory to render it. Memory required depends on the page, so this is an estimate.
    private static void CheckFreeMemory(DocumentPage page, BitmapSource bitmap)
    {
        const int minLayers = 2;
        const int minFreeMemory = 32 * 1024 * 1024;

        var size = GetSize(bitmap) * (minLayers + GetOpacityDepth(page.Visual)) + minFreeMemory;

        // Might be the case for 32-bit process.
        if (size > nint.MaxValue)
        {
            throw new OutOfMemoryException();
        }

        Marshal.FreeHGlobal(Marshal.AllocHGlobal((nint)size));
    }

    // Every nested opacity group is rendered to its own bitmap, which might be as large as the page.
    private static int GetOpacityDepth(DependencyObject visual)
    {
        var depth = 0;

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(visual); i++)
        {
            depth = Math.Max(depth, GetOpacityDepth(VisualTreeHelper.GetChild(visual, i)));
        }

        return visual is UIElement { Opacity: < 1 } or UIElement { OpacityMask: not null } ? depth + 1 : depth;
    }

    private long _supersampledBitmapsSize;

    private BitmapSource RenderPageToBitmap(DocumentPage page, double dpi, int width, int height)
    {
        const int supersamplingMaxDpi = 300;
        const int supersamplingTries = 2; // Memory might be used by the previous pages on the first try.
        const long supersampledBitmapsMaxSize = 64 * 1024 * 1024;

        if (ConverterParameters.XpsRenderOptions is { Supersampling: true } && dpi <= supersamplingMaxDpi)
        {
            for (var i = 0; i < supersamplingTries; i++)
            {
                var bitmap = RenderSupersampledPageToBitmap(page, dpi, width, height);

                // Otherwise there might be not enough memory for the next bitmaps.
                if (bitmap is null || _supersampledBitmapsSize >= supersampledBitmapsMaxSize)
                {
                    ReleaseBitmaps();
                }

                if (bitmap is not null)
                {
                    return bitmap;
                }

                CheckIfCancelled();
            }
        }

        return RenderPageToBitmap(page, () => new RenderTargetBitmap(width, height, dpi, dpi, PixelFormats.Pbgra32));
    }

    // Returns null if page is too large to be supersampled. Is not inlined to have no references to the large bitmap left in the caller.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private BitmapSource? RenderSupersampledPageToBitmap(DocumentPage page, double dpi, int width, int height)
    {
        const int scale = 2;
        const int milErrWin32Error = unchecked((int)0x88980003); // Is thrown by WPF if there is not enough memory for WriteableBitmap.

        try
        {
            var bitmap = new RenderTargetBitmap(width * scale, height * scale, dpi * scale, dpi * scale, PixelFormats.Pbgra32);

            _supersampledBitmapsSize += GetSize(bitmap);

            CheckFreeMemory(page, bitmap);

            RenderPageToBitmapOnce(page, bitmap);

            return bitmap.ScaleDown(width, height, dpi);
        }
        catch (Exception ex) when (ex is OutOfMemoryException or OverflowException or ArgumentException or COMException { HResult: milErrWin32Error })
        {
            return null;
        }
    }

    private volatile bool _disposed;

    private void DisposeInternal()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _mediator?.Dispose();
    }

    public void Dispose()
    {
        DisposeInternal();
        GC.SuppressFinalize(this);
    }

    ~Converter()
    {
        DisposeInternal();
        #if DEBUG
        System.Diagnostics.Debug.Fail("You are not supposed to be here! Use Dispose instead!");
        #endif
    }
}
