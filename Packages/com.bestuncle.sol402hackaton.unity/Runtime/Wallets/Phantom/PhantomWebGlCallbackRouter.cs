#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Sol402.Wallets.Phantom
{
    /// <summary>
    /// Hosts callbacks from the JavaScript Phantom bridge and marshals them back onto awaiting tasks.
    /// </summary>
    internal sealed class PhantomWebGlCallbackRouter : MonoBehaviour
    {
    private static PhantomWebGlCallbackRouter? _instance;

    private readonly Dictionary<string, RequestState<string>> _connectRequests = new();
    private readonly Dictionary<string, RequestState<PhantomSignResult>> _signRequests = new();
    private readonly Dictionary<string, RequestState<string>> _submitRequests = new();

        [DllImport("__Internal")] private static extern void Sol402_Phantom_RegisterHost(string hostGameObjectName);
        [DllImport("__Internal")] private static extern void Sol402_Phantom_Connect(string requestId, int onlyIfTrusted);
        [DllImport("__Internal")] private static extern void Sol402_Phantom_SignTransaction(string requestId, string transactionBase64, int submitViaWallet);
        [DllImport("__Internal")] private static extern void Sol402_Phantom_SubmitTransaction(string requestId, string transactionBase64);

        internal static PhantomWebGlCallbackRouter Instance
        {
            get
            {
                if (_instance == null)
                {
                    var host = new GameObject("Sol402PhantomBridge");
                    DontDestroyOnLoad(host);
                    _instance = host.AddComponent<PhantomWebGlCallbackRouter>();
                }

                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            Sol402_Phantom_RegisterHost(gameObject.name);
        }

        internal Task<string> ConnectAsync(bool onlyIfTrusted, CancellationToken cancellationToken)
        {
            var requestId = Guid.NewGuid().ToString("N");
            var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            var registration = cancellationToken.Register(() => CancelRequest(_connectRequests, requestId));
            _connectRequests[requestId] = new RequestState<string>(tcs, registration, cancellationToken);

            try
            {
                Sol402_Phantom_Connect(requestId, onlyIfTrusted ? 1 : 0);
            }
            catch (Exception ex)
            {
                CompleteWithException(_connectRequests, requestId, ex);
            }

            return tcs.Task;
        }

        internal Task<PhantomSignResult> SignTransactionAsync(string transactionBase64, bool submitViaWallet, CancellationToken cancellationToken)
        {
            var requestId = Guid.NewGuid().ToString("N");
            var tcs = new TaskCompletionSource<PhantomSignResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            var registration = cancellationToken.Register(() => CancelRequest(_signRequests, requestId));
            _signRequests[requestId] = new RequestState<PhantomSignResult>(tcs, registration, cancellationToken);

            try
            {
                Sol402_Phantom_SignTransaction(requestId, transactionBase64, submitViaWallet ? 1 : 0);
            }
            catch (Exception ex)
            {
                CompleteWithException(_signRequests, requestId, ex);
            }

            return tcs.Task;
        }

        internal Task SubmitTransactionAsync(string transactionBase64, CancellationToken cancellationToken)
        {
            var requestId = Guid.NewGuid().ToString("N");
            var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            var registration = cancellationToken.Register(() => CancelRequest(_submitRequests, requestId));
            _submitRequests[requestId] = new RequestState<string>(tcs, registration, cancellationToken);

            try
            {
                Sol402_Phantom_SubmitTransaction(requestId, transactionBase64);
            }
            catch (Exception ex)
            {
                CompleteWithException(_submitRequests, requestId, ex);
            }

            return tcs.Task;
        }

        // ----- JS callback entry points -----

        public void OnConnectSuccess(string payload)
        {
            if (!TryDeserialize(payload, out var envelope))
            {
                return;
            }

            if (string.IsNullOrEmpty(envelope.RequestId))
            {
                return;
            }

            if (string.IsNullOrEmpty(envelope.PublicKey))
            {
                CompleteWithException(_connectRequests, envelope.RequestId, new PhantomWalletException("Phantom connect payload missing publicKey."));
                return;
            }

            CompleteWithResult(_connectRequests, envelope.RequestId, envelope.PublicKey);
        }

        public void OnConnectError(string payload)
        {
            if (!TryDeserialize(payload, out var envelope))
            {
                return;
            }

            var message = string.IsNullOrEmpty(envelope.Message) ? "Phantom connection failed." : envelope.Message;
            CompleteWithException(_connectRequests, envelope.RequestId, new PhantomWalletException(message));
        }

        public void OnSignSuccess(string payload)
        {
            if (!TryDeserialize(payload, out var envelope))
            {
                return;
            }

            var result = new PhantomSignResult(envelope.Signature ?? string.Empty, envelope.SignedTransaction ?? string.Empty, envelope.Submitted);
            CompleteWithResult(_signRequests, envelope.RequestId, result);
        }

        public void OnSignError(string payload)
        {
            if (!TryDeserialize(payload, out var envelope))
            {
                return;
            }

            var message = string.IsNullOrEmpty(envelope.Message) ? "Phantom signing failed." : envelope.Message;
            CompleteWithException(_signRequests, envelope.RequestId, new PhantomWalletException(message));
        }

        public void OnSubmitSuccess(string payload)
        {
            if (!TryDeserialize(payload, out var envelope))
            {
                return;
            }

            CompleteWithResult(_submitRequests, envelope.RequestId, string.Empty);
        }

        public void OnSubmitError(string payload)
        {
            if (!TryDeserialize(payload, out var envelope))
            {
                return;
            }

            var message = string.IsNullOrEmpty(envelope.Message) ? "Phantom submission failed." : envelope.Message;
            CompleteWithException(_submitRequests, envelope.RequestId, new PhantomWalletException(message));
        }

        private static bool TryDeserialize(string payload, out PhantomCallbackEnvelope envelope)
        {
            envelope = default;
            if (string.IsNullOrWhiteSpace(payload))
            {
                return false;
            }

            try
            {
                envelope = JsonUtility.FromJson<PhantomCallbackEnvelope>(payload);
                return !string.IsNullOrEmpty(envelope.RequestId);
            }
            catch
            {
                return false;
            }
        }

        private void CancelRequest<T>(Dictionary<string, RequestState<T>> map, string requestId)
        {
            if (!map.Remove(requestId, out var state))
            {
                return;
            }

            state.Dispose();
            state.TaskCompletion.TrySetCanceled(state.CancellationToken);
        }

        private void CompleteWithException<T>(Dictionary<string, RequestState<T>> map, string key, Exception exception)
        {
            if (!map.Remove(key, out var state))
            {
                return;
            }

            state.Dispose();
            state.TaskCompletion.TrySetException(exception);
        }

        private void CompleteWithResult<T>(Dictionary<string, RequestState<T>> map, string key, T result)
        {
            if (!map.Remove(key, out var state))
            {
                return;
            }

            state.Dispose();
            state.TaskCompletion.TrySetResult(result);
        }

        private sealed class RequestState<T> : IDisposable
        {
            public RequestState(TaskCompletionSource<T> taskCompletion, CancellationTokenRegistration cancellation, CancellationToken cancellationToken)
            {
                TaskCompletion = taskCompletion;
                Cancellation = cancellation;
                CancellationToken = cancellationToken;
            }

            public TaskCompletionSource<T> TaskCompletion { get; }

            public CancellationTokenRegistration Cancellation { get; }

            public CancellationToken CancellationToken { get; }

            public void Dispose()
            {
                Cancellation.Dispose();
            }
        }

        [Serializable]
        private struct PhantomCallbackEnvelope
        {
            public string requestId;
            public string publicKey;
            public string signature;
            public string signedTransaction;
            public bool submitted;
            public string message;

            public string RequestId => requestId;
            public string PublicKey => publicKey;
            public string Signature => signature;
            public string SignedTransaction => signedTransaction;
            public bool Submitted => submitted;
            public string Message => message;
        }
    }
}
#endif
