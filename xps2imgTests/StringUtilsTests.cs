using System.Threading.Tasks;

using Xps2Img.Shared.Utils;

namespace Xps2ImgTests;

public sealed class StringUtilsTests
{
    [Test]
    [Arguments(@"at A.B() in C:\Users\jdoe\src\A.cs:line 48", @"at A.B() in C:\Users\%USERNAME%\src\A.cs:line 48")]
    [Arguments(@"Could not find 'c:\users\JDoe'.", @"Could not find 'c:\users\%USERNAME%'.")]
    [Arguments(@"'C:\Users\jdoe' to 'C:\Temp\1.png'", @"'C:\Users\%USERNAME%' to 'C:\Temp\1.png'")]
    [Arguments(@"D:\Profiles\jdoe\1.xps", @"D:\Profiles\%USERNAME%\1.xps")]
    [Arguments(@"C:\Users\JDOE~1\AppData\1.xps", @"C:\Users\%USERNAME%\AppData\1.xps")]
    [Arguments(@"C:\Users\John Smith\1.xps", @"C:\Users\%USERNAME%\1.xps")]
    [Arguments(@"file:///C:/Users/jdoe/1.xps", @"file:///C:/Users/%USERNAME%/1.xps")]
    [Arguments(@"at jdoe.Program.Main() in D:\jdoes\Program.cs", @"at jdoe.Program.Main() in D:\jdoes\Program.cs")]
    public async Task HideUserName_Succeeded(string text, string expected) =>
        await Assert.That(text.HideUserName("jdoe")).IsEqualTo(expected);

    [Test]
    public async Task TabsToSpaces_KeepsLineBreaks() =>
        await Assert.That("a\r\n\r\nb\tc".TabsToSpaces(4)).IsEqualTo("a   \n    \nb   c   \n");
}
