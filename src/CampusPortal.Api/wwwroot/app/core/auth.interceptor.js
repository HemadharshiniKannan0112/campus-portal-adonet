/**
 * authInterceptor - $http interceptor.
 *  - request: sends the stored JWT as "Authorization: Bearer <token>" on API calls.
 *  - responseError: on 401 (expired or invalid token) clears the session and returns to sign in.
 */
(function () {
  'use strict';

  angular.module('campusPortal').factory('authInterceptor', authInterceptor);

  authInterceptor.$inject = ['$q', '$injector', 'sessionService', 'APP_CONFIG'];
  function authInterceptor($q, $injector, sessionService, APP_CONFIG) {
    function isApiCall(url) {
      return typeof url === 'string' && url.indexOf(APP_CONFIG.apiBase + '/') === 0;
    }

    return {
      request: function (config) {
        var token = sessionService.getToken();
        if (token && isApiCall(config.url)) {
          config.headers = config.headers || {};
          config.headers.Authorization = 'Bearer ' + token;
        }
        return config;
      },

      responseError: function (rejection) {
        var url = rejection && rejection.config ? rejection.config.url : '';
        var isLoginCall = typeof url === 'string' && url.indexOf(APP_CONFIG.apiBase + '/auth/') === 0;
        if (rejection && rejection.status === 401 && isApiCall(url) && !isLoginCall) {
          sessionService.clear();
          // $location is resolved lazily to avoid a circular dependency with $http.
          $injector.get('$location').url('/login?expired=1');
        }
        return $q.reject(rejection);
      }
    };
  }
})();
