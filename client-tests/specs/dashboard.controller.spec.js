describe('DashboardController', function () {
  var $controller, $httpBackend;

  beforeEach(module('campusPortal', 'testOverrides'));
  beforeEach(inject(function (_$controller_, _$httpBackend_) {
    $controller = _$controller_; $httpBackend = _$httpBackend_;
  }));

  it('loads statistics and knows the user is a Teacher', function () {
    testHelpers.signIn('Teacher');
    $httpBackend.expectGET('/api/dashboard/stats').respond(200, {
      totalCourses: 7, totalDepartments: 5, totalCapacity: 630, totalTeachers: 1, totalStudents: 1,
      departments: [{ departmentId: 1, name: 'CSE', courseCount: 3 }, { departmentId: 2, name: 'MTH', courseCount: 1 }],
      upcomingCourses: []
    });

    var vm = $controller('DashboardController');
    $httpBackend.flush();

    expect(vm.isTeacher).toBeTrue();
    expect(vm.stats.totalCourses).toBe(7);
    expect(vm.barWidth(vm.stats.departments[0])).toBe('100%');
    expect(vm.loading).toBeFalse();
  });

  it('Student sees the read-only role and an error if stats fail', function () {
    testHelpers.signIn('Student');
    $httpBackend.expectGET('/api/dashboard/stats').respond(500);

    var vm = $controller('DashboardController');
    $httpBackend.flush();

    expect(vm.isTeacher).toBeFalse();
    expect(vm.stats).toBeNull();
    expect(vm.error).toBe('Could not load the dashboard.');
  });
});
