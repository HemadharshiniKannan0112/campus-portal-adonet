/** ShellController - top navigation, sign out and toasts (wraps every page). */
(function () {
  'use strict';

  angular.module('campusPortal').controller('ShellController', ShellController);

  ShellController.$inject = ['$location', '$route', 'sessionService', 'authService', 'toastService', 'APP_CONFIG'];
  function ShellController($location, $route, sessionService, authService, toastService, APP_CONFIG) {
    var vm = this;

    vm.edition = APP_CONFIG.edition;
    vm.toasts = toastService.toasts;
    vm.user = function () { return sessionService.getUser() || {}; };
    vm.isActive = function (path) { return $location.path() === path; };

    /** The header/footer are shown only on signed-in pages (not on Sign in / Register). */
    vm.showChrome = function () {
      var current = $route.current;
      var isGuestPage = !!(current && current.$$route && current.$$route.guest);
      return sessionService.isAuthenticated() && !isGuestPage;
    };

    vm.logout = function () {
      authService.logout();
      $location.url('/login?loggedOut=1');
    };
  }
})();
