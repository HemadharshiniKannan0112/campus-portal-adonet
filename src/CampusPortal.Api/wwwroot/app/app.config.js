/**
 * Routing, HTTP interceptor registration and route guards.
 */
(function () {
  'use strict';

  // Route guards (used in "resolve"): a rejected promise cancels the navigation.
  requireAuth.$inject = ['$q', '$location', 'sessionService'];
  function requireAuth($q, $location, sessionService) {
    if (sessionService.isAuthenticated()) return true;
    sessionService.clear();
    $location.url('/login');
    return $q.reject('not-authenticated');
  }

  requireGuest.$inject = ['$q', '$location', 'sessionService'];
  function requireGuest($q, $location, sessionService) {
    if (!sessionService.isAuthenticated()) return true;
    $location.url('/dashboard');
    return $q.reject('already-authenticated');
  }

  angular.module('campusPortal')
    .config(['$routeProvider', '$locationProvider', '$httpProvider',
      function ($routeProvider, $locationProvider, $httpProvider) {
        $locationProvider.html5Mode(true); // clean URLs: /courses instead of #!/courses

        $routeProvider
          .when('/login', {
            templateUrl: 'app/views/login.html', controller: 'LoginController', controllerAs: 'vm',
            guest: true, resolve: { guard: requireGuest }
          })
          .when('/register', {
            templateUrl: 'app/views/register.html', controller: 'RegisterController', controllerAs: 'vm',
            guest: true, resolve: { guard: requireGuest }
          })
          .when('/dashboard', {
            templateUrl: 'app/views/dashboard.html', controller: 'DashboardController', controllerAs: 'vm',
            resolve: { guard: requireAuth }
          })
          .when('/courses', {
            templateUrl: 'app/views/courses.html', controller: 'CoursesController', controllerAs: 'vm',
            resolve: { guard: requireAuth }
          })
          .when('/departments', {
            templateUrl: 'app/views/departments.html', controller: 'DepartmentsController', controllerAs: 'vm',
            resolve: { guard: requireAuth }
          })
          .when('/', { redirectTo: '/dashboard' })
          .otherwise({ templateUrl: 'app/views/not-found.html', guest: false });

        // Adds "Authorization: Bearer <token>" to every API call and handles 401 responses.
        $httpProvider.interceptors.push('authInterceptor');
      }])
    .run(['$rootScope', '$window', function ($rootScope, $window) {
      $rootScope.$on('$routeChangeSuccess', function () { $window.scrollTo(0, 0); });
    }]);
})();
