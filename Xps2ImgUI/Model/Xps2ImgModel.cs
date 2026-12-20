using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

using Xps2Img.Shared.CommandLine;
using Xps2Img.Shared.Enums;
using Xps2Img.Shared.Utils;

using Xps2ImgUI.Attributes.OptionsHolder;

namespace Xps2ImgUI.Model
{
    public partial class Xps2ImgModel : IDisposable
    {
        public Xps2ImgModel()
            : this(null)
        {
        }

        public Xps2ImgModel(UIOptions options)
        {
            InitOptionsHolder();

            (_optionsHolder.OptionsObject = options ?? new UIOptions()).Adjust();

            if (ImageName == string.Empty)
            {
                ImageName = Options.Names.Empty;
            }
        }

        public void Init()
        {
            var initOptions = _optionsHolder?.OptionsObject ?? new UIOptions();

            InitOptionsHolder();

            Debug.Assert(_optionsHolder != null);

            _optionsHolder.OptionsObject = initOptions;
        }

        public void Reset()
        {
            InitOptionsHolder();
            _optionsHolder.OptionsObject = new UIOptions();
        }

        public void Launch(ConversionType conversionType)
        {
            if (IsRunning)
            {
                throw new InvalidOperationException(Resources.Strings.UnexpectedConversionIsInProgress);  
            }

            LaunchInternal(conversionType);
        }

        public void CancelShutdownRequest() =>
            IsUserCancelled = true;

        public void Cancel()
        {
            CancelShutdownRequest();
            Stop();
        }

        private void Stop()
        {
            if (!IsRunning)
            {
                return;
            }

            IsStopPending = true;

            IsRunning = false;
        }

        public string FormatCommandLineForSave() =>
            FormatCommandLine(OptionsObject.ExcludedOnSave, true);

        public string FormatCommandLine(string[] optionsToExclude, bool includeFiltered = false) =>
            _optionsHolder.FormatCommandLine(false, includeFiltered, optionsToExclude);

        public void FireOptionsObjectChanged() =>
            OptionsObjectChanged?.Invoke(this, EventArgs.Empty);

        public UIOptions OptionsObject =>
            _optionsHolder.OptionsObject;

        public bool IsBatchMode =>
            OptionsObject.Batch;

        public bool IsUserMode =>
            !IsBatchMode;

        public string SrcFile
        {
            get => OptionsObject.SrcFile;
            set => OptionsObject.SrcFile = value;
        }

        public string OutDir =>
            OptionsObject.OutDir;

        public bool ShortenExtension
        {
            get => OptionsObject.ShortenExtension;
            set => OptionsObject.ShortenExtension = value;
        }

        public bool IgnoreExisting
        {
            get => OptionsObject.IgnoreExisting;
            set => OptionsObject.IgnoreExisting = value;
        }

        public bool Clean =>
            OptionsObject.Clean;

        private List<Interval> Pages =>
            OptionsObject.SafePages;

        private int ProcessorsNumber =>
            OptionsObject.SafeProcessorsNumber;

        private ProcessPriorityClass ProcessPriority =>
            OptionsObject.ProcessPriority;

        private string ImageName
        {
            get => OptionsObject.ImageName;
            set => OptionsObject.ImageName = value;
        }

        private bool IgnoreErrors =>
            OptionsObject.IgnoreErrors;

        public string FirstRequiredPropertyName =>
            _optionsHolder.FirstRequiredPropertyName;

        private int _isRunning;

        public bool IsRunning
        {
            get => InterlockedUtils.Get(ref _isRunning);
            private set => InterlockedUtils.Set(ref _isRunning, value);
        }

        private int _isProgressStarted;

        private bool IsProgressStarted
        {
            get => InterlockedUtils.Get(ref _isProgressStarted);
            set => InterlockedUtils.Set(ref _isProgressStarted, value);
        }

        public bool IsStopPending
        {
            get => CancelEvent.WaitOne(0);
            private set
            {
                try
                {
                    if(value)
                    {
                        CancelEvent.Set();
                    }
                    else
                    {
                        CancelEvent.Reset();
                    }               
                }
                catch(InvalidOperationException)
                {
                }
            }
        }

        public bool IsDeleteMode =>
            _conversionType == ConversionType.Delete;

        public bool CanResume
        {
            get => _processLastConvertedPage != null && _processedIntervals != null;
            set
            {
                if (value)
                {
                    return;
                }

                _processLastConvertedPage = null;
                _processedIntervals = null;
            }
        }

        public PostAction ShutdownType =>
            OptionsObject.PostAction;

        public bool ShutdownRequested =>
            ShutdownType != PostAction.DoNothing
            && !IsDeleteMode
            && (IsBatchMode || IsProgressStarted && !IsUserCancelled);

        public int PagesProcessedTotal =>
            _pagesProcessedDelta + _pagesProcessed;

        private int _pagesTotal;

        public int PagesTotal
        {
            get => _pagesTotal;
            private set
            {
                _pagesTotal = value > 0 ? value : 1;
                _errorPages = new BitArray(_pagesTotal + 1);
            }
        }

        private BitArray _errorPages;

        public List<Interval> ErrorPages =>
            _errorPages.FromBitArray();

        private const int ExitOK = Xps2Img.Shared.CommandLine.CommandLine.ReturnCode.InternalOK;

        public int ExitCode
        {
            get => Interlocked.CompareExchange(ref _processExitCode, 0, 0);
            set => Interlocked.CompareExchange(ref _processExitCode, value, ExitOK);
        }

        public event EventHandler OptionsObjectChanged;

#pragma warning disable 67
        public event EventHandler<ConversionProgressEventArgs> OutputDataReceived;
        public event EventHandler<ConversionErrorEventArgs> ErrorDataReceived;
        public event EventHandler Completed;

        public event ThreadExceptionEventHandler LaunchFailed;
        public event EventHandler LaunchSucceeded;
#pragma warning restore 67

        private EventWaitHandle CancelEvent =>
            _cancelEvent ?? (_cancelEvent = new EventWaitHandle(false, EventResetMode.ManualReset, _optionsHolder.OptionsObject.InternalCancelEventName));

        private bool IsCreationMode =>
            IsConvertMode || IsResumeMode;

        private bool IsConvertMode =>
            _conversionType == ConversionType.Convert;

        private bool IsResumeMode =>
            _conversionType == ConversionType.Resume;

        private void InitOptionsHolder()
        {
            if (_optionsHolder != null)
            {
                _optionsHolder.OptionsObjectChanged -= OptionsHolderOptionsObjectChanged;
            }

            _optionsHolder = new OptionsHolder<UIOptions>();
            _optionsHolder.OptionsObjectChanged += OptionsHolderOptionsObjectChanged;
        }

        private void OptionsHolderOptionsObjectChanged(object sender, EventArgs e) =>
            FireOptionsObjectChanged();

        private OptionsHolder<UIOptions> _optionsHolder;

        public void Dispose()
        {
            _cancelEvent?.Close();
            _cancelEvent = null;
        }
    }
}
