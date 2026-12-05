/** authService - registration, sign in and sign out against /api/auth. Uses $http. */
(function () {
  'use strict';

  angular.module('campusPortal').factory('authService', authService);

  authService.$inject = ['$http', 'sessionService', 'APP_CONFIG'];
  function authService($http, sessionService, APP_CONFIG) {
    var base = APP_CONFIG.apiBase + '/auth';

    return {
      login: login,
      register: register,
      logout: logout,
      currentUser: sessionService.getUser
    };

    /** Resolves with the signed-in user; the JWT is stored for the interceptor. */
    function login(email, password) {
      return $http.post(base + '/login', { email: email, password: password })
        .then(function (response) {
          sessionService.save(response.data);
          return response.data.user;
        });
    }

    /** payload: { fullName, dateOfBirth: 'yyyy-MM-dd', designation, email, password } */
    function register(payload) {
      return $http.post(base + '/register', payload)
        .then(function (response) {
          sessionService.save(response.data);
          return response.data.user;
        });
    }

    function logout() {
      sessionService.clear();
    }
  }
})();
