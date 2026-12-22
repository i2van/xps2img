namespace Xps2Img.Shared.CommandLine.Validators;

public sealed class FolderPathValidator : PathValidator
{
    protected override string Message => Resources.Strings.FolderPathIsNotValid;
}
