namespace Xps2Img.Shared.CommandLine.Validators;

public sealed class FilePathValidator : PathValidator
{
    protected override string Message => Resources.Strings.FilePathIsNotValid;
}
