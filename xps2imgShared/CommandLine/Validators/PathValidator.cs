using CommandLine.Validation;

using Xps2Img.Shared.TypeConverters;
using Xps2Img.Shared.Utils;

namespace Xps2Img.Shared.CommandLine.Validators;

public abstract class PathValidator : ValidatorBase
{
    // Surrounding quotes are trimmed by converter, embedded ones would change path when passed via command line.
    protected override bool IsValid(string value) =>
        !value.Trim(PathTypeConverterStatic.FileNameTrimCharacters).Contains('"') && PathUtils.TryGetAbsolutePath(value, out _);
}
