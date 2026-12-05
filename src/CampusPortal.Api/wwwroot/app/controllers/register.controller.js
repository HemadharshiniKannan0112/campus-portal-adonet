/** RegisterController - creates a Student or Teacher account (Name, DOB, Designation, Email, Password). */
(function () {
  'use strict';

  angular.module('campusPortal').controller('RegisterController', RegisterController);

  RegisterController.$inject = ['$location', '$filter', 'authService', 'apiErrors', 'toastService'];
  function RegisterController($location, $filter, authService, apiErrors, toastService) {
    var vm = this;

    vm.designations = [
      { value: 'Student', description: 'View courses and departments' },
      { value: 'Teacher', description: 'Create, edit and delete records' }
    ];
    vm.form = { fullName: '', dateOfBirth: null, designation: 'Student', email: '', password: '', confirmPassword: '' };
    vm.errors = {};
    vm.error = '';
    vm.busy = false;
    vm.maxDate = $filter('date')(new Date(), 'yyyy-MM-dd');
    vm.validate = validate;
    vm.submit = submit;

    /** Client-side validation; the API validates again. Returns an object of field -> message. */
    function validate(f) {
      var e = {};
      var name = (f.fullName || '').trim();
      if (name.length < 2) e.fullName = 'Please enter your full name.';
      if (!f.dateOfBirth) e.dateOfBirth = 'Date of birth is required.';
      else if (f.dateOfBirth >= new Date()) e.dateOfBirth = 'Date of birth must be in the past.';
      if (['Student', 'Teacher'].indexOf(f.designation) < 0) e.designation = 'Choose Student or Teacher.';
      if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test((f.email || '').trim())) e.email = 'Enter a valid email address.';
      var p = f.password || '';
      if (p.length < 8 || !/[A-Za-z]/.test(p) || !/\d/.test(p)) e.password = 'At least 8 characters, with letters and numbers.';
      if (f.confirmPassword !== p) e.confirmPassword = 'Passwords do not match.';
      return e;
    }

    function submit() {
      vm.errors = validate(vm.form);
      if (Object.keys(vm.errors).length) return;

      vm.busy = true;
      vm.error = '';
      var payload = {
        fullName: vm.form.fullName.trim(),
        dateOfBirth: $filter('date')(vm.form.dateOfBirth, 'yyyy-MM-dd'),
        designation: vm.form.designation,
        email: vm.form.email.trim(),
        password: vm.form.password
      };

      return authService.register(payload)
        .then(function () {
          toastService.notify('Welcome, ' + payload.fullName.split(' ')[0] + '! Your ' +
            payload.designation.toLowerCase() + ' account is ready.');
          $location.url('/dashboard');
        })
        .catch(function (response) {
          vm.error = apiErrors.message(response, 'Registration failed. Please try again.');
          vm.busy = false;
        });
    }
  }
})();
