/** DashboardController - greeting, role summary and statistics. */
(function () {
  'use strict';

  angular.module('campusPortal').controller('DashboardController', DashboardController);

  DashboardController.$inject = ['sessionService', 'departmentService', 'apiErrors'];
  function DashboardController(sessionService, departmentService, apiErrors) {
    var vm = this;
    var hour = new Date().getHours();

    vm.user = sessionService.getUser() || {};
    vm.isTeacher = sessionService.isTeacher();
    vm.greeting = hour < 12 ? 'Good morning' : hour < 17 ? 'Good afternoon' : 'Good evening';
    vm.stats = null;
    vm.error = '';
    vm.loading = true;
    vm.barWidth = barWidth;

    vm.ready = departmentService.getStats()
      .then(function (stats) { vm.stats = stats; })
      .catch(function (response) { vm.error = apiErrors.message(response, 'Could not load the dashboard.'); })
      .finally(function () { vm.loading = false; });

    function barWidth(department) {
      var max = 1;
      (vm.stats ? vm.stats.departments : []).forEach(function (d) { max = Math.max(max, d.courseCount); });
      return (department.courseCount / max) * 100 + '%';
    }
  }
})();
