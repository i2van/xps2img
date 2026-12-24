using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;

using CommandLine;
using CommandLine.Interfaces;
using CommandLine.Strings;
using CommandLine.Utils;

using ValidationParser = CommandLine.Validation.Parser;

namespace Xps2ImgTests;

public sealed class CommandLineReflectionTests
{
    public sealed class DoublingConverter : Int32Converter
    {
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
            2 * int.Parse((string)value, CultureInfo.InvariantCulture);
    }

    public sealed class Defaults
    {
        [DefaultValue(5)]
        public int Number { get; set; }

        [DefaultValue("10, 20")]
        public Size Size { get; set; }

        [DefaultValue("21")]
        [TypeConverter(typeof(DoublingConverter))]
        public int Converted { get; set; }

        public int WithoutDefault { get; set; } = 7;
    }

    [Test]
    public async Task SetDefaultValues_UsesAttributesAndConverters()
    {
        var defaults = new Defaults();

        ReflectionUtils.SetDefaultValues(defaults);

        await Assert.That(defaults.Number).IsEqualTo(5);
        await Assert.That(defaults.Size).IsEqualTo(new Size(10, 20));
        await Assert.That(defaults.Converted).IsEqualTo(42);
        await Assert.That(defaults.WithoutDefault).IsEqualTo(7);
    }

    [Test]
    public async Task SetDefaultValues_SkipsFilteredProperties()
    {
        var defaults = new Defaults();

        ReflectionUtils.SetDefaultValues(defaults, static propertyInfo => propertyInfo.Name != nameof(Defaults.Number));

        await Assert.That(defaults.Number).IsEqualTo(0);
        await Assert.That(defaults.Converted).IsEqualTo(42);
    }

    [Test]
    public async Task GetPropertyName_SupportsValueAndReferenceTypes()
    {
        var defaults = new Defaults();
        var node = new Node();

        await Assert.That(ReflectionUtils.GetPropertyName(() => defaults.Number)).IsEqualTo(nameof(Defaults.Number));
        await Assert.That(ReflectionUtils.GetPropertyName(() => node.Next)).IsEqualTo(nameof(Node.Next));
    }

    [Test]
    public async Task FirstOrNewAttribute_UsesFallbackIfMissing()
    {
        var number = typeof(Defaults).GetProperty(nameof(Defaults.Number))!;
        var withoutDefault = typeof(Defaults).GetProperty(nameof(Defaults.WithoutDefault))!;

        await Assert.That(number.FirstOrNewAttribute(static () => new DefaultValueAttribute(1)).Value).IsEqualTo(5);
        await Assert.That(withoutDefault.FirstOrNewAttribute(static () => new DefaultValueAttribute(1)).Value).IsEqualTo(1);
    }

    public class NodeBase
    {
        private readonly List<string> _names = [];

        public List<string> Names => _names;
    }

    public sealed class Node : NodeBase
    {
        public int Id { get; set; }
        public Node? Next { get; set; }
        public Node[] Children { get; set; } = [];
    }

    [Test]
    public async Task DeepClone_CopiesObjectGraph()
    {
        var node = new Node { Id = 1, Children = [new Node { Id = 2 }] };
        node.Names.Add("name");
        node.Next = node;

        var clone = node.DeepClone();

        await Assert.That(clone).IsNotSameReferenceAs(node);
        await Assert.That(clone.Id).IsEqualTo(1);
        await Assert.That(clone.Next).IsSameReferenceAs(clone);
        await Assert.That(clone.Children[0]).IsNotSameReferenceAs(node.Children[0]);
        await Assert.That(clone.Children[0].Id).IsEqualTo(2);

        // Private field of the base class.
        await Assert.That(clone.Names).IsNotSameReferenceAs(node.Names);
        await Assert.That(clone.Names[0]).IsEqualTo("name");
    }

    public sealed class ReadOnlySample
    {
        [ReadOnly(false)]
        public int Value { get; set; }
    }

    [Test]
    public async Task SetReadOnly_ChangesDescriptor()
    {
        ReflectionUtils.SetReadOnly<ReadOnlySample>(true, nameof(ReadOnlySample.Value));
        var isReadOnly = IsReadOnly();

        ReflectionUtils.SetReadOnly<ReadOnlySample>(false, nameof(ReadOnlySample.Value));

        await Assert.That(isReadOnly).IsTrue();
        await Assert.That(IsReadOnly()).IsFalse();

        static bool IsReadOnly() =>
            TypeDescriptor.GetProperties(typeof(ReadOnlySample))[nameof(ReadOnlySample.Value)]!.IsReadOnly;
    }

    private static class Strings
    {
        public static string Public => "public";
        internal static string Internal => "internal";
    }

    [Test]
    [Arguments("Public", "public")]
    [Arguments("Internal", "internal")]
    [Arguments("Missing", "Missing")]
    public async Task GetString_ReturnsKeyIfMissing(string key, string expected) =>
        await Assert.That(new StringsSource(typeof(Strings)).GetString(key)).IsEqualTo(expected);

    public sealed class RejectingValidator : IValidator
    {
        public void Validate(string value) => Validate(value, null);
        public void Validate(string value, Func<string, bool>? validationPredicate) => throw new FormatException(value);
    }

    public sealed class ValidatedOptions
    {
        [Option("Number", 'n', ArgumentExpectancy.Required, ConverterType = typeof(DoublingConverter))]
        [TypeConverter(typeof(DoublingConverter))]
        public int Number { get; set; }

        [Option("Rejected", 'r', ArgumentExpectancy.Required, ValidationExpression = typeof(RejectingValidator))]
        public string? Rejected { get; set; }
    }

    [Test]
    public async Task ValidationParser_CreatesValidatorByType() =>
        await Assert.That(ValidationParser.Parse(typeof(RejectingValidator))).IsTypeOf<RejectingValidator>();

    [Test]
    public async Task Parse_CreatesConvertersAndValidators()
    {
        var invalidProperties = new List<string?>();

        var options = CommandLine.Parser.Parse<ValidatedOptions>("-n 4 -r value", "test", true, (propertyName, _) => invalidProperties.Add(propertyName))!;

        await Assert.That(options.Number).IsEqualTo(8);
        await Assert.That(options.Rejected).IsNull();
        await Assert.That(invalidProperties.Count).IsEqualTo(1);
        await Assert.That(invalidProperties[0]).IsEqualTo(nameof(ValidatedOptions.Rejected));
    }

    public sealed class UsageOptions
    {
        [Option("First line\nSecond line", 's', ArgumentExpectancy.Required)]
        public string? Short { get; set; }

        [Option("Third line", 'l', ArgumentExpectancy.Required)]
        public string? LongOption { get; set; }
    }

    [Test]
    public async Task GetUsageString_AlignsDescriptionsWithSpaces()
    {
        var usage = CommandLine.Parser.GetUsageString<UsageOptions>();

        await Assert.That(usage).DoesNotContain("\t");
        await Assert.That(usage).Contains("  -s, --short=short         First line" + Environment.NewLine);
        await Assert.That(usage).Contains(Environment.NewLine + new string(' ', 28) + "Second line" + Environment.NewLine);
        await Assert.That(usage).Contains("  -l, --long-option=option  Third line" + Environment.NewLine);
    }

#if DEBUG
    public sealed class ReadOnlyOptions
    {
        [Option("Value", 'v', ArgumentExpectancy.Required)]
        public string? Value => null;
    }

    [Test]
    public async Task Parse_RejectsPropertyWithoutSetter()
    {
        var exception = await Assert.That(static () => CommandLine.Parser.Parse<ReadOnlyOptions>("-v 1", true)).Throws<ArgumentException>();

        await Assert.That(exception!.Message).Contains("Public setter should be specified");
    }
#endif
}
