/** LoginController - verifies email and password and stores the JWT. */
(function () {
  'use strict';

  angular.module('campusPortal').controller('LoginController', LoginController);

  LoginController.$inject = ['$location', 'authService', 'apiErrors'];
  function LoginController($location, authService, apiErrors) {
    var vm = this;
    var query = $location.search();

    vm.email = '';
    vm.password = '';
    vm.error = '';
    vm.busy = false;
    vm.loggedOut = !!query.loggedOut;
    vm.expired = !!query.expired;
    vm.submit = submit;

    function submit() {
      vm.error = '';
      if (!vm.email || !vm.email.trim() || !vm.password) {
        vm.error = 'Please enter your email and password.';
        return;
      }
      vm.busy = true;
      return authService.login(vm.email.trim(), vm.password)
        .then(function () {
          $location.url('/dashboard');
        })
        .catch(function (response) {
          vm.error = apiErrors.message(response, 'Sign in failed. Please try again.');
          vm.busy = false;
        });
    }
  }
})();
