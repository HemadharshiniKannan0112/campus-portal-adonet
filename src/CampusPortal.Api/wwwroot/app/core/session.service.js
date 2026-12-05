/**
 * sessionService - keeps the JWT and the signed-in user in localStorage.
 * Role helpers drive the role-based UI (Student = read only, Teacher = full CRUD).
 */
(function () {
  'use strict';

  angular.module('campusPortal').factory('sessionService', sessionService);

  sessionService.$inject = ['$window', 'APP_CONFIG'];
  function sessionService($window, APP_CONFIG) {
    var keys = APP_CONFIG.storageKeys;

    function read(key) {
      try { return $window.localStorage.getItem(key); } catch (e) { return null; }
    }
    function write(key, value) {
      try { $window.localStorage.setItem(key, value); } catch (e) { /* storage unavailable */ }
    }
    function remove(key) {
      try { $window.localStorage.removeItem(key); } catch (e) { /* storage unavailable */ }
    }

    var service = {
      save: save,
      clear: clear,
      getToken: getToken,
      getUser: getUser,
      isAuthenticated: isAuthenticated,
      hasRole: hasRole,
      isTeacher: function () { return hasRole('Teacher'); },
      isStudent: function () { return hasRole('Student'); }
    };
    return service;

    /** Stores the AuthResponse returned by /api/auth/login or /api/auth/register. */
    function save(auth) {
      write(keys.token, auth.token);
      write(keys.user, angular.toJson(auth.user));
      write(keys.expiresAt, auth.expiresAt || '');
    }

    function clear() {
      remove(keys.token);
      remove(keys.user);
      remove(keys.expiresAt);
    }

    function getToken() {
      return read(keys.token);
    }

    function getUser() {
      var raw = read(keys.user);
      if (!raw) return null;
      try { return angular.fromJson(raw); } catch (e) { return null; }
    }

    function isAuthenticated() {
      if (!getToken() || !getUser()) return false;
      var expiresAt = read(keys.expiresAt);
      if (expiresAt) {
        var expiry = new Date(expiresAt).getTime();
        if (!isNaN(expiry) && expiry <= Date.now()) return false;
      }
      return true;
    }

    /** True when the signed-in user has the role (or one of a comma-separated list of roles). */
    function hasRole(roles) {
      if (!isAuthenticated()) return false;
      var designation = (getUser().designation || '').toLowerCase();
      return String(roles || '').split(',').some(function (r) {
        return r.trim().toLowerCase() === designation;
      });
    }
  }
})();
