using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Xps.Packaging;

using Xps2ImgLib.Utils;
using Xps2ImgLib.Utils.Disposables;

namespace Xps2ImgLib
{
    public partial class Converter : IDisposable
    {
        private readonly Func<bool> _cancelConversionFunc;
        private readonly IMediator _mediator;

        // ReSharper disable once MemberCanBePrivate.Global
        public string XpsFileName { get; }

        public State ConverterState { get; }
        public Parameters ConverterParameters { get; private set; }

        private void CheckIfCancelled()
        {
            if (_cancelConversionFunc?.Invoke() == true)
            {
                throw new ConversionCancelledException();
            }
        }

        private Converter(string xpsFileName, Func<bool> cancelConversionFunc, bool useWorkerThread)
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

        private XpsDocument _xpsDocument;
        // ReSharper disable once IdentifierTypo
        private DocumentPaginator _documentPaginator;

        public static Converter Create(string xpsFileName, Func<bool> cancelConversionFunc = null, bool useWorkerThread = true) =>
            new Converter(xpsFileName, cancelConversionFunc, useWorkerThread);

        private void OpenDocument()
        {
            _xpsDocument = new XpsDocument(XpsFileName, FileAccess.Read);
            _documentPaginator = (_xpsDocument.GetFixedDocumentSequence() ?? new FixedDocumentSequence()).DocumentPaginator;

            PageCount = _documentPaginator.PageCount;
        }

        private static void FixDocumentMemoryLeak()
        {
            const BindingFlags invokeBindingFlags = BindingFlags.InvokeMethod | BindingFlags.NonPublic;

            var contextLayoutManagerType = Assembly.GetAssembly(typeof(UIElement)).GetType("System.Windows.ContextLayoutManager");
            var contextLayoutManager = contextLayoutManagerType.InvokeMember("From", invokeBindingFlags | BindingFlags.Static, null, null, new object[] { Dispatcher.CurrentDispatcher });
            contextLayoutManagerType.InvokeMember("UpdateLayout", invokeBindingFlags | BindingFlags.Instance, null, contextLayoutManager, null);
        }

        private void CloseDocument()
        {
            try
            {
                if (_xpsDocument != null)
                {
                    FixDocumentMemoryLeak();
                    _xpsDocument.Close();
                }
            }
            catch
            {
                // Ignored.
            }
        }

        // ReSharper disable EventNeverSubscribedTo.Global
        public event EventHandler<ProgressEventArgs> OnProgress;
        public event EventHandler<ErrorEventArgs> OnError;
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
                throw new ObjectDisposedException("Document is already closed.");
            }

            _mediator.Convert(
                () => ConvertInternal(parameters),
                args => OnProgress?.Invoke(this, args),
                args => OnError?.Invoke(this, args)
            );
        }

        // ReSharper disable once MemberCanBePrivate.Global
        public static string GetOutputDirFor(string xpsFileName, string outputDir, bool create = false)
        {
            var isOutputDirEmpty = string.IsNullOrEmpty(outputDir);

            if (isOutputDirEmpty && string.IsNullOrEmpty(xpsFileName))
            {
                return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            }

            if (isOutputDirEmpty)
            {
                // ReSharper disable once AssignNullToNotNullAttribute
                outputDir = Path.Combine(Path.GetDirectoryName(xpsFileName), Path.GetFileNameWithoutExtension(xpsFileName));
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

                if (parameters.BaseImageName == null)
                {
                    parameters.BaseImageName = Path.GetFileNameWithoutExtension(XpsFileName) + '-';
                }

                var outputDir = parameters.OutputDir = GetOutputDirFor(XpsFileName, parameters.OutputDir, !parameters.Test && !parameters.Clean);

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

        private static void DeleteImage(Parameters parameters, string fileName, Action<string> progressCallback = null)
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
                File.Delete("thumbs.db");
                Directory.Delete(activeDir);
            }
            catch
            {
            }
        }

        private void SetVisualProperties(DependencyObject visual)
        {
            var xpsRenderOptions = ConverterParameters.XpsRenderOptions;

            if (xpsRenderOptions == null)
            {
                return;
            }

            if (xpsRenderOptions.HighQualityBitmapScalingMode)
            {
                RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
            }

            SetPropertyValue(xpsRenderOptions.AnimatedTextHintingMode,    "VisualTextHintingMode",   TextHintingMode.Animated);
            SetPropertyValue(xpsRenderOptions.ClearTypeTextRenderingMode, "VisualTextRenderingMode", TextRenderingMode.ClearType);

            void SetPropertyValue<T>(bool set, string propertyName, T value)
            {
                if (set)
                {
                    typeof(Visual).GetProperty(propertyName, BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(visual, value, null);
                }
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

                    if (ConverterParameters.ConverterOutOfMemoryStrategy == null || ++triesCount >= ConverterParameters.ConverterOutOfMemoryStrategy.Tries)
                    {
                        throw;
                    }

                    Thread.Sleep(ConverterParameters.ConverterOutOfMemoryStrategy.SleepInterval);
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
}