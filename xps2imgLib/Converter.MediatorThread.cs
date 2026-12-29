using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Windows.Threading;

namespace Xps2ImgLib;

public partial class Converter
{
    private sealed class MediatorThread : IMediator
    {
        private readonly AutoResetEvent _mainEvent = new AutoResetEvent(false);
        private readonly AutoResetEvent _workerEvent = new AutoResetEvent(false);

        // Set by Init.
        private Action _actionDispose = null!;
        private Thread _converterThread = null!;

        private volatile Action? _currentAction;
        private Exception? _exception;

        private volatile bool _isDisposing;
        private volatile bool _isCompleted;
        private bool _isEventHandlerFailed;

        public void Init(Action actionCreate, Action actionDispose)
        {
            _actionDispose = actionDispose;

            _currentAction = actionCreate;

            _converterThread = new Thread(WorkerThread);
            _converterThread.SetApartmentState(ApartmentState.STA);
            _converterThread.Start();

            WaitForWorker();
        }

        private void WorkerThread()
        {
            var isDisposed = false;

            while (!isDisposed)
            {
                try
                {
                    _exception = null;

                    // Stop request might be overwritten by the conversion being started by another thread.
                    if (_isDisposing || IsStopRequested)
                    {
                        // Dispose action fails as well if WPF can't be loaded, it should not be repeated.
                        isDisposed = true;
                        _actionDispose();
                        Dispatcher.CurrentDispatcher.InvokeShutdown();
                        continue;
                    }

                    _currentAction();
                    _isCompleted = true;
                    SwitchToMainAndWait();
                }
                catch (Exception ex)
                {
                    _exception = ex;

                    // Main thread waits for this thread to finish.
                    if (!_isDisposing && !isDisposed)
                    {
                        SwitchToMainAndWait();
                    }
                }
            }

            // Conversion might still wait for this thread if converter is disposed by event handler.
            SwitchToMain();
        }

        private void WaitForWorker()
        {
            _workerEvent.WaitOne();

            var ex = _exception;
            _exception = null;

            if (ex is not null)
            {
                throw ex;
            }
        }

        private void SwitchToWorker() =>
            _mainEvent.Set();              

        private void SwitchToMain() =>
            _workerEvent.Set();

        private void SwitchToMainAndWait()
        {
            SwitchToMain();
            _mainEvent.WaitOne();
        }

        public void Convert(Action convertAction, Action<ProgressEventArgs> fireProgress, Action<ErrorEventArgs> fireError)
        {
            _exception = null;
            _isCompleted = false;
            _currentAction = convertAction;

            while (true)
            {
                SwitchToWorker();
                WaitForWorker();

                // Completed conversion is not cancelled if converter is disposed by another thread right after it.
                if (_isCompleted)
                {
                    break;
                }

                if (_isDisposing)
                {
                    throw new ConversionCancelledException();
                }

                try
                {
                    FireIfNotNull(_progressEventArgs, fireProgress);
                    FireIfNotNull(_errorEventArgs, fireError);
                }
                catch
                {
                    CancelConversion();
                    throw;
                }
            }
        }

        // Otherwise the next conversion would continue this one.
        private void CancelConversion()
        {
            _isEventHandlerFailed = true;

            SwitchToWorker();
            _workerEvent.WaitOne();

            _isEventHandlerFailed = false;
        }

        public void RequestStop() =>
            _currentAction = null;

        [MemberNotNullWhen(false, nameof(_currentAction))]
        private bool IsStopRequested =>
            _currentAction is null;

        private ProgressEventArgs? _progressEventArgs;
        private ErrorEventArgs? _errorEventArgs;

        private void SetEventArgs(ProgressEventArgs? progressEventArgs, ErrorEventArgs? errorEventArgs)
        {
            _exception = null;
            _progressEventArgs = progressEventArgs;
            _errorEventArgs = errorEventArgs;
        }

        private void SetEventArgs(ProgressEventArgs progressEventArgs) =>
            SetEventArgs(progressEventArgs, null);

        private void SetEventArgs(ErrorEventArgs errorEventArgs) =>
            SetEventArgs(null, errorEventArgs);

        public void FireOnProgress(ProgressEventArgs args)
        {
            SetEventArgs(args);
            SwitchToMainAndWaitForEventHandler();
        }

        public void FireOnError(ErrorEventArgs args)
        {
            SetEventArgs(args);
            SwitchToMainAndWaitForEventHandler();
        }

        // Conversion should not be continued if event handler has failed.
        private void SwitchToMainAndWaitForEventHandler()
        {
            SwitchToMainAndWait();

            if (_isDisposing || _isEventHandlerFailed)
            {
                throw new ConversionCancelledException();
            }
        }

        private static void FireIfNotNull<T>(T? args, Action<T> fireAction) where T : EventArgs
        {
            if (args is not null)
            {
                fireAction(args);
            }
        }

        public void Dispose()
        {
            _isDisposing = true;

            RequestStop();
            SwitchToWorker();

            // Thread can't wait for itself if converter is disposed by cancellation callback, it finishes on its own then.
            if (Thread.CurrentThread != _converterThread)
            {
                try
                {
                    _converterThread.Join();
                }
                catch
                {
                    // ignored
                }
            }

            GC.SuppressFinalize(this);
        }
    }
}
