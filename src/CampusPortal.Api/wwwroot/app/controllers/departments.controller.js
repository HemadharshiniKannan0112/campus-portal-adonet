/** DepartmentsController - departments with course counts (read only for everyone). */
(function () {
  'use strict';

  angular.module('campusPortal').controller('DepartmentsController', DepartmentsController);

  DepartmentsController.$inject = ['departmentService', 'apiErrors'];
  function DepartmentsController(departmentService, apiErrors) {
    var vm = this;
    vm.departments = null;
    vm.error = '';

    vm.ready = departmentService.getAll()
      .then(function (list) { vm.departments = list; })
      .catch(function (response) { vm.error = apiErrors.message(response, 'Could not load departments.'); });
  }
})();
