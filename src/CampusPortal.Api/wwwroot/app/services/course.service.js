/** courseService - CRUD calls for /api/courses. Create/update/delete succeed only for Teachers. */
(function () {
  'use strict';

  angular.module('campusPortal').factory('courseService', courseService);

  courseService.$inject = ['$http', 'APP_CONFIG'];
  function courseService($http, APP_CONFIG) {
    var base = APP_CONFIG.apiBase + '/courses';

    function data(response) { return response.data; }

    return {
      getAll: function (filters) {
        var params = {};
        if (filters && filters.search && filters.search.trim()) params.search = filters.search.trim();
        if (filters && filters.departmentId) params.departmentId = filters.departmentId;
        return $http.get(base, { params: params }).then(data);
      },
      getById: function (id) { return $http.get(base + '/' + id).then(data); },
      create: function (course) { return $http.post(base, course).then(data); },
      update: function (id, course) { return $http.put(base + '/' + id, course).then(data); },
      remove: function (id) { return $http.delete(base + '/' + id); }
    };
  }
})();
