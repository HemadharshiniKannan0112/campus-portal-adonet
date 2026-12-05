/** departmentService - departments list and dashboard statistics. */
(function () {
  'use strict';

  angular.module('campusPortal').factory('departmentService', departmentService);

  departmentService.$inject = ['$http', 'APP_CONFIG'];
  function departmentService($http, APP_CONFIG) {
    function data(response) { return response.data; }

    return {
      getAll: function () { return $http.get(APP_CONFIG.apiBase + '/departments').then(data); },
      getStats: function () { return $http.get(APP_CONFIG.apiBase + '/dashboard/stats').then(data); }
    };
  }
})();
