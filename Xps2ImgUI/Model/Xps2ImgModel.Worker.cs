using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;

using Xps2Img.Shared.CommandLine;
using Xps2Img.Shared.Utils;

using Xps2ImgLib;

using ReturnCode = Xps2Img.Shared.CommandLine.CommandLine.ReturnCode;

namespace Xps2ImgUI.Model;

internal partial class Xps2ImgModel
{
    private static readonly int _originalWorkerThreads;
    private static readonly int _originalCompletionPortThreads;

    static Xps2ImgModel() =>
        ThreadPool.GetMinThreads(out _originalWorkerThreads, out _originalCompletionPortThreads);

    private void LaunchInternal(ConversionType conversionType)
    {
        _conversionType = conversionType;

        // Reset state before worker is queued, otherwise worker might discard cancellation.
        IsStopPending = false;
        IsErrorReported = false;
        IsProgressStarted = false;
        IsUserCancelled = false;
        IsShutdownCancelled = false;

        _processExitCode = ExitOK;

        IsRunning = true;

        ThreadPool.QueueUserWorkItem(_ => WorkerThread());
    }

    private void WorkerInit()
    {
        _threadsLeft = 0;
        _pagesProcessed = 0;

        _threadsCount = IsCreationMode ? ProcessorsNumber : 1;

        _errorPages = new BitArray(1);
    }

    private static void AdjustMinThreads(int reserve) =>
        ThreadPool.SetMinThreads(_originalWorkerThreads + reserve, _originalCompletionPortThreads);

    private void WorkerStart()
    {
        var intervals = SplitIntervals().ToList();

        AdjustMinThreads(intervals.Count);

        _appMutex = new Mutex(true, _optionsHolder.OptionsObject.InternalParentAppMutexName);

        _processLastConvertedPage = null;

        var processLastConvertedPage = new List<ProcessLastPage>();

        foreach (var interval in intervals)
        {
            // Conversion might be cancelled while document was being opened.
            if (IsStopPending)
            {
                break;
            }

            var processCommandLine = string.Format("{0} -" + Options.ShortOptions.Pages + " \"{1}\" {2}",
                                        FormatCommandLine(Options.ExcludedOnLaunch),
                                        IntervalUtils.ToString(interval),
                                        IsCreationMode ? string.Empty : Options.Names.Clean);
            var process = StartProcess(processCommandLine);
            Interlocked.Increment(ref _threadsLeft);
            processLastConvertedPage.Add(new ProcessLastPage(process));
        }

        _processLastConvertedPage = _processedIntervals is not null
                                        ? processLastConvertedPage.ToArray()
                                        : null;
    }

    private void WorkerCleanup()
    {
        IsRunning = false;

        IsStopPending = false;

        _appMutex?.Close();
        _appMutex = null;

        if (!IsSingleProcessor)
        {
            BoostProcessPriority(false);
        }

        if (IsUserCancelled)
        {
            ExitCode = ReturnCode.UserCancelled;
        }

        AdjustMinThreads(0);
    }

    // Cancellation takes precedence over errors which happened after it.
    private void SetErrorExitCode(int exitCode) =>
        ExitCode = IsUserCancelled ? ReturnCode.UserCancelled : exitCode;

    private void WorkerError(Exception ex)
    {
        SetErrorExitCode(ReturnCode.Failed);

        Stop();

        WaitAllWorkers(false);

        if (!IsErrorReported)
        {
            LaunchFailed?.Invoke(this, new ThreadExceptionEventArgs(ex));
        }
    }

    private void WorkerCheckPreconditions()
    {
        if (IsResumeMode && !CanResume)
        {
            throw new InvalidOperationException(Resources.Strings.UnexpectedResumeIsNotAvailable);
        }

        if (!IsResumeMode)
        {
            CanResume = false;
        }
    }

    private void WorkerThread()
    {
        var failed = false;

        try
        {
            WorkerCheckPreconditions();
            WorkerInit();
            WorkerStart();

            LaunchSucceeded?.Invoke(this, EventArgs.Empty);

            WaitAllWorkers(true);
        }
        catch (Exception ex)
        {
            failed = true;
            WorkerError(ex);
        }
        finally
        {
            CanResume = (failed || IsUserCancelled) && IsCreationMode;

            WorkerCleanup();

            Completed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void WaitAllWorkers(bool checkExitCode)
    {
        while (Interlocked.CompareExchange(ref _threadsLeft, 0, 0) != 0)
        {
            ThrowIfProcessFailed();
            Thread.Sleep(1000);
        }

        ThrowIfProcessFailed();

        void ThrowIfProcessFailed()
        {
            if (checkExitCode && ExitCode != ExitOK)
            {
                throw new Exception(Resources.Strings.ProcessorHasTerminated);
            }
        }
    }

    private int GetDocumentPageCount()
    {
        using (var converter = Converter.Create(SrcFile!))
        {
            return converter.PageCount;
        }
    }

    private List<Interval> GetDocumentIntervals()
    {
        List<Interval> intervals = [.. Pages.Select(static interval => interval.Clone())];

        var pageCount = GetDocumentPageCount();

        if (pageCount == 0)
        {
            throw new IndexOutOfRangeException(Resources.Strings.DocumentHasNoPages);
        }

        if (!intervals.Validate(pageCount))
        {
            SetErrorExitCode(ReturnCode.InvalidPages);
            throw new IndexOutOfRangeException(string.Format(Resources.Strings.PagesSpecifiedAreOutOfRangeFormat, pageCount)); 
        }

        intervals.SetEndValue(pageCount);

        _errorPages = new BitArray(pageCount + 1);

        return intervals;
    }

    private IEnumerable<List<Interval>> SplitIntervals()
    {
        _pagesProcessedDelta = 0;

        if (!IsSingleProcessor)
        {
            BoostProcessPriority(true);
        }

        var totalIntervals = GetDocumentIntervals();
        var intervals = CanResume ? _processedIntervals.FromBitArray() : totalIntervals;

        if (intervals.Any())
        {
            PagesTotal = totalIntervals.GetTotalLength();

            if (CanResume)
            {
                _pagesProcessedDelta = totalIntervals.GetTotalLength() - intervals.GetTotalLength();
                if (_pagesProcessedDelta < 0) _pagesProcessedDelta = 0;
            }

            _processedIntervals = intervals.ToBitArray();
            return intervals.SplitBy(_threadsCount);
        }

        _threadsCount = 1;
        _processedIntervals = null;

        return new List<List<Interval>> { new List<Interval>() };
    }

    private void BoostProcessPriority(bool boost)
    {
        try
        {
            var process = Process.GetCurrentProcess();

            var processPriorityClass = _originalProcessPriorityClass;
            
            if (boost)
            {
                _originalProcessPriorityClass = process.PriorityClass;

                ProcessPriorityClass? boostedPriorityClass = ProcessPriority switch
                {
                    ProcessPriorityClass.Normal      => ProcessPriorityClass.AboveNormal,
                    ProcessPriorityClass.AboveNormal => ProcessPriorityClass.High,
                    _ => null
                };

                if (boostedPriorityClass is null)
                {
                    return;
                }

                processPriorityClass = boostedPriorityClass.Value;
            }

            process.PriorityClass = processPriorityClass;
        }
        catch
        {
            // Ignored.
        }
    }

    private Process StartProcess(string commandLine)
    {
        var consoleEncoding = Encoding.UTF8;

        var processStartInfo = new ProcessStartInfo(Program.Xps2ImgExecutable, commandLine)
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = consoleEncoding,
            StandardErrorEncoding = consoleEncoding
        };

        var process = new Process { StartInfo = processStartInfo };

        process.OutputDataReceived += OutputDataReceivedHandler;
        process.ErrorDataReceived += ErrorDataReceivedHandler;
        process.Exited += ExitedHandler;

        process.Start();

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        // ExitedHandler waits for the output, so it should be called after reading has been started. Event is raised even if process has exited already.
        process.EnableRaisingEvents = true;

        return process;
    }

    private void FreeProcessResources(Process process)
    {
        process.CancelOutputRead();
        process.CancelErrorRead();

        process.OutputDataReceived -= OutputDataReceivedHandler;
        process.ErrorDataReceived -= ErrorDataReceivedHandler;

        process.Close();
    }

    private bool IsSingleProcessor =>
        _threadsCount == 1;

    private ProcessLastPage[]? _processLastConvertedPage;
    private BitArray? _processedIntervals;

    private int _pagesProcessed;
    private int _pagesProcessedDelta;

    private int _threadsLeft;
    private int _threadsCount;

    private int _processExitCode;

    private ConversionType _conversionType;

    private int _isErrorReported;

    private bool IsErrorReported
    {
        get => InterlockedUtils.Get(ref _isErrorReported);
        set => InterlockedUtils.Set(ref _isErrorReported, value);
    }

    private int _isUserCancelled;

    private bool IsUserCancelled
    {
        get => InterlockedUtils.Get(ref _isUserCancelled);
        set => InterlockedUtils.Set(ref _isUserCancelled, value);
    }

    private int _isShutdownCancelled;

    private bool IsShutdownCancelled
    {
        get => InterlockedUtils.Get(ref _isShutdownCancelled);
        set => InterlockedUtils.Set(ref _isShutdownCancelled, value);
    }

    private EventWaitHandle? _cancelEvent;
    private Mutex? _appMutex;

    private ProcessPriorityClass _originalProcessPriorityClass;

    private sealed class ProcessLastPage
    {
        public Process Process { get; }
        public int Page { get; set; }

        public ProcessLastPage(Process process) =>
            Process = process;
    }
}
