mergeInto(LibraryManager.library, {
  $Sol402Phantom: {
    hostName: null,

    ensureProvider: function (requestId) {
      if (typeof window === "undefined" || !window.solana) {
        Sol402Phantom.dispatchFailure("OnConnectError", requestId, "Phantom provider not found. Install the Phantom wallet extension.");
        return null;
      }

      var provider = window.solana.isPhantom ? window.solana : (window.solana.solana ? window.solana.solana : window.solana);
      if (!provider || !provider.isPhantom) {
        Sol402Phantom.dispatchFailure("OnConnectError", requestId, "Active wallet provider is not Phantom.");
        return null;
      }

      return provider;
    },

    dispatchSuccess: function (method, requestId, payload) {
      if (!Sol402Phantom.hostName) {
        return;
      }

      payload.requestId = requestId;
      SendMessage(Sol402Phantom.hostName, method, JSON.stringify(payload));
    },

    dispatchFailure: function (method, requestId, message) {
      if (!Sol402Phantom.hostName) {
        return;
      }

      SendMessage(
        Sol402Phantom.hostName,
        method,
        JSON.stringify({ requestId: requestId, message: message || "Unknown Phantom error" })
      );
    },

    base64ToBytes: function (base64) {
      var binary = atob(base64);
      var length = binary.length;
      var bytes = new Uint8Array(length);
      for (var i = 0; i < length; i++) {
        bytes[i] = binary.charCodeAt(i);
      }
      return bytes;
    },

    bytesToBase64: function (bytes) {
      var binary = "";
      for (var i = 0; i < bytes.length; i++) {
        binary += String.fromCharCode(bytes[i]);
      }
      return btoa(binary);
    },

    base58Alphabet: "123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz",

    bytesToBase58: function (bytes) {
      if (!bytes || bytes.length === 0) {
        return "";
      }

      var zeros = 0;
      while (zeros < bytes.length && bytes[zeros] === 0) {
        zeros++;
      }

      var input = bytes.slice();
      var encoded = [];

      for (var start = zeros; start < input.length;) {
        var carry = 0;
        for (var i = start; i < input.length; i++) {
          var value = input[i] & 0xff;
          var temp = carry * 256 + value;
          input[i] = Math.floor(temp / 58);
          carry = temp % 58;
        }

        encoded.push(Sol402Phantom.base58Alphabet[carry]);

        while (start < input.length && input[start] === 0) {
          start++;
        }
      }

      var result = "";
      for (var i = 0; i < zeros; i++) {
        result += "1";
      }

      for (var i = encoded.length - 1; i >= 0; i--) {
        result += encoded[i];
      }

      return result;
    }
  },

  Sol402_Phantom_RegisterHost: function (namePtr) {
    Sol402Phantom.hostName = UTF8ToString(namePtr);
  },

  Sol402_Phantom_Connect: function (requestIdPtr, onlyIfTrusted) {
    var requestId = UTF8ToString(requestIdPtr);
    var provider = Sol402Phantom.ensureProvider(requestId);
    if (!provider) {
      return;
    }

    provider
      .connect({ onlyIfTrusted: !!onlyIfTrusted })
      .then(function (response) {
        var key = response && response.publicKey ? response.publicKey : response;
        var base58 = key && key.toBase58 ? key.toBase58() : (key && key.toString ? key.toString() : "");
        if (!base58 && provider.publicKey && provider.publicKey.toBase58) {
          base58 = provider.publicKey.toBase58();
        }
        if (!base58) {
          Sol402Phantom.dispatchFailure("OnConnectError", requestId, "Phantom returned an empty public key.");
          return;
        }

        Sol402Phantom.dispatchSuccess("OnConnectSuccess", requestId, { publicKey: base58 });
      })
      .catch(function (err) {
        var message = err && err.message ? err.message : "Phantom refused the connection request.";
        Sol402Phantom.dispatchFailure("OnConnectError", requestId, message);
      });
  },

  Sol402_Phantom_SignTransaction: function (requestIdPtr, transactionBase64Ptr, submitViaWallet) {
    var requestId = UTF8ToString(requestIdPtr);
    var base64 = UTF8ToString(transactionBase64Ptr);
    var provider = Sol402Phantom.ensureProvider(requestId);
    if (!provider) {
      return;
    }

    var payload = Sol402Phantom.base64ToBytes(base64);

    if (!!submitViaWallet) {
      provider
        .signAndSendTransaction(payload)
        .then(function (result) {
          var signature = result && result.signature ? result.signature : result;
          if (!signature && result && result.publicKey) {
            signature = result.publicKey;
          }
          if (!signature) {
            Sol402Phantom.dispatchFailure("OnSignError", requestId, "Phantom did not return a transaction signature.");
            return;
          }

          Sol402Phantom.dispatchSuccess("OnSignSuccess", requestId, {
            signature: signature,
            signedTransaction: "",
            submitted: true
          });
        })
        .catch(function (err) {
          var message = err && err.message ? err.message : "Phantom rejected the transaction.";
          Sol402Phantom.dispatchFailure("OnSignError", requestId, message);
        });
      return;
    }

    var web3 = window.solanaWeb3 || window.solanaWeb3Js || (provider && provider.solanaWeb3) || null;
    if (!web3 || (!web3.Transaction && !web3.VersionedTransaction)) {
      console.warn("Sol402: @solana/web3.js not detected. Falling back to signAndSendTransaction for Phantom.");
      provider
        .signAndSendTransaction(payload)
        .then(function (result) {
          var signature = result && result.signature ? result.signature : result;
          Sol402Phantom.dispatchSuccess("OnSignSuccess", requestId, {
            signature: signature || "",
            signedTransaction: "",
            submitted: true
          });
        })
        .catch(function (err) {
          var message = err && err.message ? err.message : "Phantom rejected the transaction.";
          Sol402Phantom.dispatchFailure("OnSignError", requestId, message);
        });
      return;
    }

    try {
      var transaction;
      if (web3.VersionedTransaction && payload[0] === 1) {
        transaction = web3.VersionedTransaction.deserialize(payload);
      } else if (web3.Transaction && web3.Transaction.from) {
        transaction = web3.Transaction.from(payload);
      } else {
        transaction = web3.VersionedTransaction ? web3.VersionedTransaction.deserialize(payload) : null;
      }

      if (!transaction) {
        Sol402Phantom.dispatchFailure("OnSignError", requestId, "Unable to decode transaction for Phantom signing.");
        return;
      }

      provider
        .signTransaction(transaction)
        .then(function (signed) {
          var signedBytes;
          if (signed.serialize) {
            signedBytes = signed.serialize();
          } else if (signed.toBytes) {
            signedBytes = signed.toBytes();
          } else {
            signedBytes = payload;
          }

          var encodedTx = Sol402Phantom.bytesToBase64(new Uint8Array(signedBytes));
          var sigArray = signed.signatures ? signed.signatures[0] : null;
          var signature = "";
          if (sigArray && sigArray.signature) {
            signature = sigArray.signature instanceof Uint8Array ? Sol402Phantom.bytesToBase58(sigArray.signature) : sigArray.signature;
          } else if (sigArray instanceof Uint8Array) {
            signature = Sol402Phantom.bytesToBase58(sigArray);
          } else if (signed.signature && signed.signature instanceof Uint8Array) {
            signature = Sol402Phantom.bytesToBase58(signed.signature);
          }

          Sol402Phantom.dispatchSuccess("OnSignSuccess", requestId, {
            signature: signature,
            signedTransaction: encodedTx,
            submitted: false
          });
        })
        .catch(function (err) {
          var message = err && err.message ? err.message : "Phantom rejected the transaction.";
          Sol402Phantom.dispatchFailure("OnSignError", requestId, message);
        });
    } catch (error) {
      var message = error && error.message ? error.message : "Unexpected error while preparing Phantom transaction.";
      Sol402Phantom.dispatchFailure("OnSignError", requestId, message);
    }
  },

  Sol402_Phantom_SubmitTransaction: function (requestIdPtr, transactionBase64Ptr) {
    var requestId = UTF8ToString(requestIdPtr);
    var base64 = UTF8ToString(transactionBase64Ptr);
    var provider = Sol402Phantom.ensureProvider(requestId);
    if (!provider) {
      return;
    }

    if (provider.request) {
      provider
        .request({ method: "sendTransaction", params: [base64, { encoding: "base64" }] })
        .then(function (signature) {
          Sol402Phantom.dispatchSuccess("OnSubmitSuccess", requestId, { signature: signature || "" });
        })
        .catch(function (err) {
          var message = err && err.message ? err.message : "Phantom failed to submit the transaction.";
          Sol402Phantom.dispatchFailure("OnSubmitError", requestId, message);
        });
      return;
    }

    provider
      .signAndSendTransaction(Sol402Phantom.base64ToBytes(base64))
      .then(function (result) {
        var signature = result && result.signature ? result.signature : result;
        Sol402Phantom.dispatchSuccess("OnSubmitSuccess", requestId, { signature: signature || "" });
      })
      .catch(function (err) {
        var message = err && err.message ? err.message : "Phantom failed to submit the transaction.";
        Sol402Phantom.dispatchFailure("OnSubmitError", requestId, message);
      });
  }
});
