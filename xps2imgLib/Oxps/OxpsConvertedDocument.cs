using System;
using System.IO;
using System.IO.Packaging;
using System.Windows.Documents;
using System.Windows.Xps.Packaging;

namespace Xps2ImgLib.Oxps;

// The whole OXPS document converted to XPS in memory.
internal sealed class OxpsConvertedDocument : IDisposable
{
    private readonly Uri _packageUri = new Uri($"memorystream://{Guid.NewGuid():N}.xps");

    private readonly Package _package;
    private readonly XpsDocument _xpsDocument;

    // ReSharper disable once IdentifierTypo
    public DocumentPaginator DocumentPaginator { get; }

    public OxpsConvertedDocument(string oxpsFileName)
    {
        var xpsStream = new MemoryStream();

        using (var oxpsStream = File.OpenRead(oxpsFileName))
        {
            OxpsConverter.Convert(oxpsStream, xpsStream);
        }

        xpsStream.Position = 0;

        _package = Package.Open(xpsStream, FileMode.Open, FileAccess.Read);

        // Fonts and images are resolved by the package URI.
        PackageStore.AddPackage(_packageUri, _package);

        try
        {
            _xpsDocument = new XpsDocument(_package, CompressionOption.NotCompressed, _packageUri.AbsoluteUri);

            DocumentPaginator = (_xpsDocument.GetFixedDocumentSequence() ?? throw new InvalidDataException("Document has no pages.")).DocumentPaginator;
            DocumentPaginator.ComputePageCount();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        PackageStore.RemovePackage(_packageUri);

        // Null if constructor has failed.
        _xpsDocument?.Close();
        _package.Close();
    }
}
