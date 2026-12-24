using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using CommandLine.GetOpt;
using CommandLine.Interfaces;
using CommandLine.Strings;
using CommandLine.Utils;

using Gnu.Getopt;

namespace CommandLine;

public static partial class Parser
{
    private static IList<LongOptEx> GetOptionsList(Type optionsObjectType)
    {
        var optionsObject = Activator.CreateInstance(optionsObjectType)!;
        return GetOptionsList(optionsObject);
    }

    private static IList<LongOptEx> GetOptionsList(object optionsObject, bool ignoreDefault = false)
    {
        const BindingFlags bindingFlags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        var result = new List<LongOptEx>();

        // ReSharper disable once LoopCanBeConvertedToQuery
        foreach (var propertyInfo in optionsObject.GetType().GetProperties(bindingFlags))
        {
            var optionAttribute = (OptionAttribute?)propertyInfo.GetCustomAttributes(typeof(OptionAttribute), true).FirstOrDefault();

            if (optionAttribute is not null && (optionAttribute.Flags & OptionFlags.Ignore) == 0)
            {
                result.Add(optionAttribute.Create(optionsObject, propertyInfo, ignoreDefault));
            }
        }

        return result;
    }

    private static readonly string[] HelpOpt = { "-h", "--help" };
    
    public static bool IsUsageRequested(string[] args) =>
        !args.Any() || args.Length == 1 && HelpOpt.Contains(args.First());

    private static StringsSource? _stringsSource;

    public static void RegisterStringsSource<TStringsSource>() =>
        _stringsSource = new StringsSource(typeof(TStringsSource));

    public static IStringsSourceKeyProvider StringsSourceKeyProvider
    {
        get;
        set => field = value ?? DefaultStringsSourceKeyProvider.Instance;
    } = DefaultStringsSourceKeyProvider.Instance;

    private static string GetDescription<T>(string? id)
    {
        var key = StringsSourceKeyProvider.FormatKey(typeof(T), id, "Description");
        return _stringsSource?.GetString(key) ?? key;
    }

    // ReSharper disable UnusedMember.Global

    public static T? Parse<T>(string cmdline) where T : class =>
        Parse<T>(cmdline, ApplicationName, false);

    public static T? Parse<T>(string cmdline, string applicationName) where T : class =>
        Parse<T>(cmdline, applicationName, false);

    public static T? Parse<T>(string cmdline, bool ignoreErrors) where T : class =>
        Parse<T>(cmdline, ApplicationName, ignoreErrors);

    public static T? Parse<T>(string[] args, bool ignoreErrors) where T : class =>
        Parse<T>(args, ApplicationName, ignoreErrors);

    // ReSharper restore UnusedMember.Global

    public static T? Parse<T>(string cmdline, string applicationName, bool ignoreErrors, Action<string?, string>? invalidOptionAction = null, Action<string>? optionAction = null) where T : class =>
        Parse<T>(CommandLineToArgv(cmdline), applicationName, ignoreErrors, invalidOptionAction, optionAction);

    public static T? Parse<T>(string[] args) where T : class =>
        Parse<T>(args, ApplicationName);

    public static T? Parse<T>(string[] args, string applicationName) where T : class =>
        Parse<T>(args, applicationName, false);

    // invalidOptionAction accepts property name (null if option is unknown, has no value or argument is unexpected) and error message; it is called even if errors are ignored.
    // optionAction accepts property name of every option specified, even if its value is default or invalid.
    public static T? Parse<T>(string[] args, string applicationName, bool ignoreErrors, Action<string?, string>? invalidOptionAction = null, Action<string>? optionAction = null) where T : class
    {
        var optionsObjectType = typeof(T);

        IntegrityCheck.Perform(optionsObjectType, GetOptionsList(optionsObjectType));

        var optionsObject = (T)Activator.CreateInstance(optionsObjectType)!;
        var longOpts = GetOptionsList(optionsObject).ToArray();

        // ReSharper disable once CoVariantArrayConversion
        var getopt = new Getopt(applicationName, args, longOpts.BuildOptString(), longOpts, false);

        var isValid = true;

        int opt;

        // Named args.
        while ((opt = getopt.getopt()) != -1)
        {
            if (opt == '?')
            {
                // Optopt is not printable for unknown long options and for ones without short option; Optind is already advanced for them.
                var option = getopt.Optopt > ShortOptionType.Auto ? $"-{(char)getopt.Optopt}" : args[Math.Max(getopt.Optind - 1, 0)];
                invalidOptionAction?.Invoke(null, string.Format(Resources.Strings.Message_InvalidOption, option));

                if (!ignoreErrors)
                {
                    return null;
                }

                continue;
            }

            var namedOption = longOpts.FirstOrDefault(l => l.Val == opt);
            if (namedOption is not null)
            {
                optionAction?.Invoke(namedOption.BoundPropertyName);
                namedOption.SetPropertyValue(getopt.Optarg, DisplayError);
            }
        }

        var unnamedArgsLen = args.Length - getopt.Optind;

        // Unnamed args.
        var unnamedArgs = new string[unnamedArgsLen];

        Array.Copy(args, getopt.Optind, unnamedArgs, 0, unnamedArgsLen);

        var currentOption = 0;
        foreach (var longOptEx in longOpts)
        {
            // Properties of the derived class go first, so named options might precede unnamed ones.
            if (!longOptEx.IsUnnamed)
            {
                continue;
            }

            var hasUnnamedOption = currentOption < unnamedArgs.Length;

            if (!ignoreErrors && longOptEx.IsRequired && !hasUnnamedOption)
            {
                DisplayError(longOptEx, string.Format(Resources.Strings.Message_OptNotSpecified, ApplicationName, longOptEx.DisplayName));
                return null;
            }

            if (hasUnnamedOption)
            {
                optionAction?.Invoke(longOptEx.BoundPropertyName);
                longOptEx.SetPropertyValue(unnamedArgs[currentOption++], DisplayError);
            }
        }

        // Most likely path with spaces is not quoted, so wrong folder would be used.
        if (currentOption < unnamedArgs.Length)
        {
            var message = string.Format(Resources.Strings.Message_UnexpectedArgument, unnamedArgs[currentOption]);
            invalidOptionAction?.Invoke(null, message);

            if (!ignoreErrors)
            {
                Console.Error.WriteLine("{0}: {1}", ApplicationName, message);
                isValid = false;
            }
        }

        return isValid ? optionsObject : null;

        void DisplayError(LongOptEx longOptEx, string message)
        {
            invalidOptionAction?.Invoke(longOptEx.BoundPropertyName, message);

            if (!ignoreErrors)
            {
                Console.Error.WriteLine(Resources.Strings.Format_OptionError, ApplicationName, longOptEx.OptionNameToString(), message);
                isValid = false;
            }
        }
    }
}
