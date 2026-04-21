mergeInto(LibraryManager.library, {

  YG_ShowInterstitial: function () {
    function ensureSDK() {
      if (window.ysdk) return Promise.resolve(window.ysdk);
      if (window.__yg_sdk_promise) return window.__yg_sdk_promise;

      if (typeof YaGames === 'undefined' || !YaGames.init) {
        return Promise.reject(new Error('[YandexSDK] YaGames is undefined'));
      }

      window.__yg_sdk_promise = YaGames.init().then(function (sdk) {
        window.ysdk = sdk;
        console.log('[YandexSDK] ysdk initialized (from jslib)', sdk);
        return sdk;
      });

      return window.__yg_sdk_promise;
    }

    var closedSent = false;

    function safeClose() {
      if (closedSent) return;
      closedSent = true;
      try { SendMessage('YandexAdsBridge', 'OnInterstitialClosed'); } catch (e) {}
    }

    // fallback если SDK не прислал закрытие
    setTimeout(function () {
      if (!closedSent) {
        console.warn('[YandexSDK] Interstitial timeout fallback');
        safeClose();
      }
    }, 30000);

    ensureSDK()
      .then(function (sdk) {
        return sdk.adv.showFullscreenAdv({
          callbacks: {
            onClose: function () {
              safeClose();
            },
            onError: function (err) {
              console.warn('[YandexSDK] Interstitial error', err);
              safeClose();
            }
          }
        });
      })
      .catch(function (e) {
        console.warn('[YandexSDK] Interstitial failed before show', e);
        safeClose();
      });
  },

  YG_ShowRewarded: function () {
    function ensureSDK() {
      if (window.ysdk) return Promise.resolve(window.ysdk);
      if (window.__yg_sdk_promise) return window.__yg_sdk_promise;

      if (typeof YaGames === 'undefined' || !YaGames.init) {
        return Promise.reject(new Error('[YandexSDK] YaGames is undefined'));
      }

      window.__yg_sdk_promise = YaGames.init().then(function (sdk) {
        window.ysdk = sdk;
        console.log('[YandexSDK] ysdk initialized (from jslib)', sdk);
        return sdk;
      });

      return window.__yg_sdk_promise;
    }

    var closedSent = false;

    function safeClose() {
      if (closedSent) return;
      closedSent = true;
      try { SendMessage('YandexAdsBridge', 'OnRewardedClosed'); } catch (e) {}
    }

    // fallback если SDK не прислал закрытие
    setTimeout(function () {
      if (!closedSent) {
        console.warn('[YandexSDK] Rewarded timeout fallback');
        safeClose();
      }
    }, 35000);

    ensureSDK()
      .then(function (sdk) {
        return sdk.adv.showRewardedVideo({
          callbacks: {
            onOpen: function () {},
            onRewarded: function () {
              try { SendMessage('YandexAdsBridge', 'OnRewardedSuccess'); } catch (e) {}
            },
            onClose: function () {
              safeClose();
            },
            onError: function (err) {
              console.warn('[YandexSDK] Rewarded error', err);
              safeClose();
            }
          }
        });
      })
      .catch(function (e) {
        console.warn('[YandexSDK] Rewarded failed before show', e);
        safeClose();
      });
  }
});
