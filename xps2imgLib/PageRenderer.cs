using System;
using System.Drawing;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media.Imaging;

namespace Xps2ImgLib
{
    public class PageRenderer : IPageRenderer
    {
        private readonly DocumentPaginator _documentPaginator;
        private readonly int _pageNumber;

        private readonly Func<DocumentPage, double, int, int, RenderTargetBitmap> _renderToBitmapFunc;

        private readonly Action<string> _fireOnProgressAction;
        private readonly Action _checkIfCancelledAction;
        
        public PageRenderer(
            DocumentPaginator documentPaginator,
            int pageNumber,
            Converter.Parameters parameters,
            Func<DocumentPage, double, int, int, RenderTargetBitmap> renderToBitmapFunc,
            Action<string> fireOnProgressAction,
            Action checkIfCancelledAction)
        {
            _documentPaginator = documentPaginator;
            _pageNumber = pageNumber;
            _renderToBitmapFunc = renderToBitmapFunc;
            _fireOnProgressAction = fireOnProgressAction;
            _checkIfCancelledAction = checkIfCancelledAction;

            Parameters = parameters;
        }

        public Converter.Parameters Parameters { get; }

        public RenderTargetBitmap GetBitmap(Size? requiredSize = null) =>
            GetBitmap(false, requiredSize);

        public RenderTargetBitmap GetDefaultBitmap() =>
            GetBitmap(true);

        public Size GetBitmapSize()
        {
            return CalculateAndApplyPageSize(_documentPaginator, _pageNumber, false, Parameters, ApplyPageSizeFunc, null);

            Size ApplyPageSizeFunc(DocumentPage page, double dpi, int width, int height) => new Size(width, height);
        }

        public void FireOnProgress(string fileName) =>
            _fireOnProgressAction(fileName);

        public void ThrowIfCancelled() =>
            _checkIfCancelledAction();

        private RenderTargetBitmap GetBitmap(bool renderDefault = false, Size? requiredSize = null) =>
            CalculateAndApplyPageSize(_documentPaginator, _pageNumber, renderDefault, Parameters, _renderToBitmapFunc, requiredSize);

        private static T CalculateAndApplyPageSize<T>(DocumentPaginator documentPaginator, int pageNumber, bool renderDefault, Converter.Parameters parameters, Func<DocumentPage, double, int, int, T> applyPageSizeFunc, Size? actualSize)
        {
            const double dpiConst = 96.0;

            var dpi = renderDefault ? dpiConst : parameters.Dpi;

            var size = actualSize ?? (!renderDefault && parameters.RequiredSize.HasValue ? parameters.RequiredSize.Value : new Size());

            try
            {
                using (var page = documentPaginator.GetPage(pageNumber))
                {
                    CalcDpi(size.Width,  page.Size.Width);
                    CalcDpi(size.Height, page.Size.Height);

                    var ratio = dpi / dpiConst;

                    return applyPageSizeFunc(page, dpi, (int)Math.Round(page.Size.Width * ratio), (int)Math.Round(page.Size.Height * ratio));

                    void CalcDpi(int requiredSize, double pageSize)
                    {
                        if (requiredSize > 0)
                        {
                            dpi = requiredSize / pageSize * dpiConst;
                        }
                    }
                }
            }
            catch (XamlParseException ex)
            {
                throw new ConversionFailedException(ex.Message, pageNumber + 1, ex);
            }
        }
    }
}
