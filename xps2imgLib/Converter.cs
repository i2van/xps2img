using System;
using System.IO;
using System.IO.Packaging;
using System.Linq;
using System.Text;
using System.Threading;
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
    }

    public void Convert(Parameters parameters)
    {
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

            CheckIfCancelled();

            if (parameters.BaseImageName is null)
            {
                parameters.BaseImageName = Path.GetFileNameWithoutExtension(XpsFileName) + '-';
            }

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
            DeleteImage(parameters, fileName);
            if (!parameters.IgnoreErrors)
            {
                throw;
            }

            _mediator.FireOnError(new ErrorEventArgs(ex));
        }
    }

    private static void DeleteImage(Parameters parameters, string fileName, Action<string>? progressCallback = null)
    {
        var fullFileName = fileName + ImageWriter.GetImageExtension(parameters.ImageType, parameters.ShortenExtension);

        if (!parameters.Test)
        {
            File.Delete(fullFileName);
        }

        progressCallback?.Invoke(fullFileName);
    }

    private static void PostClean(Parameters parameters, string activeDir)
    {
        if (!parameters.Clean || parameters.Test)
        {
            return;
        }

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

    private RenderTargetBitmap RenderPageToBitmap(DocumentPage page, Func<RenderTargetBitmap> renderTargetBitmapFactory)
    {
        var triesCount = 0;

        while (true)
        {
            try
            {
                var bitmap = renderTargetBitmapFactory();

                RenderPageToBitmapOnce(page, bitmap);

                return bitmap;
            }
            catch (OutOfMemoryException)
            {
                CheckIfCancelled();

                if (ConverterParameters.ConverterOutOfMemoryStrategy is not { } outOfMemoryStrategy || ++triesCount >= outOfMemoryStrategy.Tries)
                {
                    throw;
                }

                Thread.Sleep(outOfMemoryStrategy.SleepInterval);
            }
        }
    }

    private RenderTargetBitmap RenderPageToBitmap(DocumentPage page, double dpi, int width, int height) =>
        RenderPageToBitmap(page, () => new RenderTargetBitmap(width, height, dpi, dpi, PixelFormats.Pbgra32));

    private bool _disposed;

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
