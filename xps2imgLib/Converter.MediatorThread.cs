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

        private Action? _currentAction;
        private Exception? _exception;

        private bool _isDisposing;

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
            while (true)
            {
                try
                {
                    _exception = null;

                    if (IsStopRequested)
                    {
                        _actionDispose();
                        Dispatcher.CurrentDispatcher.InvokeShutdown();
                        return;
                    }

                    _currentAction();
                    SwitchToMainAndWait();
                }
                catch (Exception ex)
                {
                    _exception = ex;

                    // Main thread waits for this thread to finish.
                    if (!_isDisposing)
                    {
                        SwitchToMainAndWait();
                    }
                }
            }
        }

        private void WaitForWorker()
        {
            _workerEvent.WaitOne();

            var ex = _exception;
            _exception = null;

            if (ex is null)
            {
                return;
            }

            RequestStop();
            SwitchToWorker();

            throw ex;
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
            _currentAction = convertAction;

            while (true)
            {
                SwitchToWorker();
                WaitForWorker();

                if (IsStopRequested)
                {
                    break;
                }

                FireIfNotNull(_progressEventArgs, fireProgress);
                FireIfNotNull(_errorEventArgs, fireError);
            }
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

            if (_isDisposing)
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

            try
            {
                _converterThread.Join();
            }
            catch
            {
                // ignored
            }

            GC.SuppressFinalize(this);
        }
    }
}
