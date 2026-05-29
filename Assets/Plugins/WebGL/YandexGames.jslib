mergeInto(LibraryManager.library, {

  YG_GetPreferredLanguageCode: function () {
    function normalizeLanguage(rawLanguage) {
      if (window.__ygNormalizeLanguage) {
        return window.__ygNormalizeLanguage(rawLanguage);
      }

      var raw = (rawLanguage || '').toString().toLowerCase();
      var primary = raw.split('-')[0].split('_')[0];
      if (primary === 'ru' || primary === 'be' || primary === 'uk' || primary === 'kk' || primary === 'uz') {
        return 'ru';
      }
      return 'en';
    }

    function browserLanguage() {
      if (window.__ygDetectBrowserLanguage) {
        return window.__ygDetectBrowserLanguage();
      }
      var languages = navigator.languages && navigator.languages.length ? navigator.languages : [navigator.language || navigator.userLanguage || ''];
      return languages[0] || '';
    }

    var rawLanguage = '';
    if (window.ysdk && window.ysdk.environment && window.ysdk.environment.i18n) {
      rawLanguage = window.ysdk.environment.i18n.lang;
    } else if (window.__yg_language_raw) {
      rawLanguage = window.__yg_language_raw;
    } else {
      rawLanguage = browserLanguage();
    }

    var language = normalizeLanguage(rawLanguage);
    if (window.__ygSetLanguage) {
      language = window.__ygSetLanguage(rawLanguage);
    } else {
      window.__yg_language = language;
    }

    return language === 'ru' ? 0 : 1;
  },

  YG_RequestSdkLanguage: function () {
    function ensureSDK() {
      if (window.__ygEnsureSDK) return window.__ygEnsureSDK();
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

    ensureSDK()
      .then(function (sdk) {
        var rawLanguage = sdk && sdk.environment && sdk.environment.i18n ? sdk.environment.i18n.lang : '';
        var language = window.__ygSetLanguage ? window.__ygSetLanguage(rawLanguage) : (window.__yg_language || 'ru');
        try { SendMessage('YandexSdkBridge', 'OnSdkLanguageReceived', language); } catch (e) {}
      })
      .catch(function () {
        var fallback = window.__yg_language || 'ru';
        try { SendMessage('YandexSdkBridge', 'OnSdkLanguageReceived', fallback); } catch (e) {}
      });
  },

  YG_LoadingReady: function () {
    function ensureSDK() {
      if (window.__ygEnsureSDK) return window.__ygEnsureSDK();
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

    ensureSDK()
      .then(function (sdk) {
        if (sdk && sdk.features && sdk.features.LoadingAPI && sdk.features.LoadingAPI.ready) {
          sdk.features.LoadingAPI.ready();
          console.log('[YandexSDK] LoadingAPI.ready()');
        }
      })
      .catch(function (e) {
        console.warn('[YandexSDK] LoadingAPI.ready() skipped', e);
      });
  },

  YG_GameplayStart: function () {
    function ensureSDK() {
      if (window.__ygEnsureSDK) return window.__ygEnsureSDK();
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

    ensureSDK()
      .then(function (sdk) {
        if (sdk && sdk.features && sdk.features.GameplayAPI && sdk.features.GameplayAPI.start) {
          sdk.features.GameplayAPI.start();
          console.log('[YandexSDK] GameplayAPI.start()');
        }
      })
      .catch(function (e) {
        console.warn('[YandexSDK] GameplayAPI.start() skipped', e);
      });
  },

  YG_GameplayStop: function () {
    function ensureSDK() {
      if (window.__ygEnsureSDK) return window.__ygEnsureSDK();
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

    ensureSDK()
      .then(function (sdk) {
        if (sdk && sdk.features && sdk.features.GameplayAPI && sdk.features.GameplayAPI.stop) {
          sdk.features.GameplayAPI.stop();
          console.log('[YandexSDK] GameplayAPI.stop()');
        }
      })
      .catch(function (e) {
        console.warn('[YandexSDK] GameplayAPI.stop() skipped', e);
      });
  },

  YG_ShowInterstitial: function () {
    function ensureSDK() {
      if (window.__ygEnsureSDK) return window.__ygEnsureSDK();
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
      if (window.__ygEnsureSDK) return window.__ygEnsureSDK();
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
