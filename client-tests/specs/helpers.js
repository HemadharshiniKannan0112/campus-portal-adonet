/* Shared helpers for the Jasmine specs. */
window.testHelpers = {
  /** Writes a signed-in session for the given role straight into localStorage. */
  signIn: function (role) {
    var user = { userId: role === 'Teacher' ? 1 : 2, fullName: role === 'Teacher' ? 'Dr. Meera Raman' : 'Arjun Kumar',
                 designation: role, email: role.toLowerCase() + '@campus.edu' };
    localStorage.setItem('campusPortalAdoNet.token', 'fake-jwt-' + role);
    localStorage.setItem('campusPortalAdoNet.user', JSON.stringify(user));
    localStorage.setItem('campusPortalAdoNet.expiresAt', new Date(Date.now() + 3600 * 1000).toISOString());
    return user;
  },

  signOut: function () {
    localStorage.removeItem('campusPortalAdoNet.token');
    localStorage.removeItem('campusPortalAdoNet.user');
    localStorage.removeItem('campusPortalAdoNet.expiresAt');
  },

  /** Loads a view template from the Karma server (synchronously) so it can be put in $templateCache. */
  loadView: function (name) {
    var xhr = new XMLHttpRequest();
    xhr.open('GET', '/base/src/CampusPortal.Api/wwwroot/app/views/' + name, false);
    xhr.send();
    if (xhr.status !== 200) throw new Error('Could not load view ' + name);
    return xhr.responseText;
  },

  courses: [
    { courseId: 1, courseCode: 'CSE101', title: 'Introduction to Programming', credits: 4, capacity: 120,
      instructorName: 'Dr. Meera Raman', startDate: '2027-01-11', departmentId: 1, departmentCode: 'CSE',
      departmentName: 'Computer Science & Engineering' },
    { courseId: 2, courseCode: 'MTH150', title: 'Discrete Mathematics', credits: 3, capacity: 100,
      instructorName: 'Dr. Kavya Nair', startDate: '2027-01-13', departmentId: 2, departmentCode: 'MTH',
      departmentName: 'Mathematics' }
  ],

  departments: [
    { departmentId: 1, code: 'CSE', name: 'Computer Science & Engineering', courseCount: 1, totalCredits: 4 },
    { departmentId: 2, code: 'MTH', name: 'Mathematics', courseCount: 1, totalCredits: 3 }
  ]
};

afterEach(function () { window.testHelpers.signOut(); });

/*
 * Test-only module loaded after 'campusPortal':
 *  - the Karma page has no <base href>, so html5Mode must not require one;
 *  - route templates are answered with an empty page so $httpBackend does not
 *    complain when ngRoute reacts to the initial URL.
 */
angular.module('testOverrides', [])
  .config(['$locationProvider', function ($locationProvider) {
    $locationProvider.html5Mode({ enabled: true, requireBase: false });
  }])
  .run(['$templateCache', function ($templateCache) {
    ['login', 'register', 'dashboard', 'courses', 'departments', 'not-found'].forEach(function (v) {
      $templateCache.put('app/views/' + v + '.html', '<div></div>');
    });
  }]);
