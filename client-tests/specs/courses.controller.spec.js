describe('CoursesController', function () {
  var $controller, $httpBackend, $timeout, toastService;

  beforeEach(module('campusPortal', 'testOverrides'));
  beforeEach(inject(function (_$controller_, _$httpBackend_, _$timeout_, _toastService_) {
    $controller = _$controller_; $httpBackend = _$httpBackend_; $timeout = _$timeout_; toastService = _toastService_;
    $httpBackend.whenGET('/api/departments').respond(200, testHelpers.departments);
  }));
  afterEach(function () {
    $httpBackend.verifyNoOutstandingExpectation();
    $httpBackend.verifyNoOutstandingRequest();
  });

  function create(role) {
    testHelpers.signIn(role);
    return $controller('CoursesController');
  }

  // ---------- Successful API responses ----------

  it('loads courses and departments on start', function () {
    $httpBackend.expectGET('/api/courses').respond(200, testHelpers.courses);
    var vm = create('Student');
    expect(vm.loading).toBeTrue();

    $httpBackend.flush();

    expect(vm.loading).toBeFalse();
    expect(vm.courses.length).toBe(2);
    expect(vm.departments.length).toBe(2);
    expect(vm.countLabel()).toBe('2 courses');
  });

  it('Teacher creates a course: POST, success toast, list reloaded', function () {
    $httpBackend.expectGET('/api/courses').respond(200, []);
    var vm = create('Teacher');
    $httpBackend.flush();

    vm.openCreate();
    angular.extend(vm.form, { courseCode: 'cse330', title: 'Cloud Computing', instructorName: 'Dr. Meera Raman',
                              startDate: new Date(2027, 1, 1), departmentId: '1' });
    $httpBackend.expectPOST('/api/courses', function (body) {
      var c = JSON.parse(body);
      return c.courseCode === 'cse330' && c.startDate === '2027-02-01' && c.departmentId === 1 && c.credits === 3;
    }).respond(201, { courseId: 9 });
    $httpBackend.expectGET('/api/courses').respond(200, testHelpers.courses);

    vm.save();
    $httpBackend.flush();

    expect(vm.form).toBeNull();
    expect(toastService.toasts[0].message).toBe('Course CSE330 created.');
  });

  it('Teacher edits a course: the form is pre-filled and PUT is used', function () {
    $httpBackend.expectGET('/api/courses').respond(200, testHelpers.courses);
    var vm = create('Teacher');
    $httpBackend.flush();

    vm.openEdit(vm.courses[0]);
    expect(vm.form.courseCode).toBe('CSE101');
    expect(vm.form.startDate instanceof Date).toBeTrue();
    expect(vm.form.departmentId).toBe('1');

    vm.form.title = 'Programming in C#';
    $httpBackend.expectPUT('/api/courses/1').respond(200, {});
    $httpBackend.expectGET('/api/courses').respond(200, testHelpers.courses);
    vm.save();
    $httpBackend.flush();

    expect(toastService.toasts[0].message).toBe('Course CSE101 updated.');
  });

  it('Teacher deletes a course after confirming', function () {
    $httpBackend.expectGET('/api/courses').respond(200, testHelpers.courses);
    var vm = create('Teacher');
    $httpBackend.flush();

    vm.askDelete(vm.courses[1]);
    $httpBackend.expectDELETE('/api/courses/2').respond(204);
    $httpBackend.expectGET('/api/courses').respond(200, [testHelpers.courses[0]]);
    vm.confirmDelete();
    $httpBackend.flush();

    expect(vm.deleting).toBeNull();
    expect(vm.courses.length).toBe(1);
  });

  it('search box reloads the list after a short pause (debounce)', function () {
    $httpBackend.expectGET('/api/courses').respond(200, testHelpers.courses);
    var vm = create('Student');
    $httpBackend.flush();

    vm.filters.search = 'math';
    vm.onFiltersChanged();
    vm.onFiltersChanged();              // typing again restarts the timer
    $httpBackend.expectGET('/api/courses?search=math').respond(200, [testHelpers.courses[1]]);
    $timeout.flush();
    $httpBackend.flush();

    expect(vm.courses.length).toBe(1);
  });

  // ---------- Error / failure responses ----------

  it('shows an error message when the list cannot be loaded', function () {
    $httpBackend.expectGET('/api/courses').respond(503, { detail: 'The database is not available right now. Please try again shortly.' });
    var vm = create('Student');
    $httpBackend.flush();

    expect(vm.courses).toEqual([]);
    expect(vm.error).toBe('The database is not available right now. Please try again shortly.');
  });

  it('keeps the form open and shows the API error when saving fails (duplicate code)', function () {
    $httpBackend.expectGET('/api/courses').respond(200, testHelpers.courses);
    var vm = create('Teacher');
    $httpBackend.flush();

    vm.openCreate();
    angular.extend(vm.form, { courseCode: 'CSE101', title: 'Duplicate', instructorName: 'X',
                              startDate: new Date(2027, 0, 1), departmentId: '1' });
    $httpBackend.expectPOST('/api/courses').respond(409, { detail: "A course with code 'CSE101' already exists." });
    vm.save();
    $httpBackend.flush();

    expect(vm.form).not.toBeNull();
    expect(vm.formError).toBe("A course with code 'CSE101' already exists.");
    expect(vm.saving).toBeFalse();
  });

  it('shows an error toast when delete fails', function () {
    $httpBackend.expectGET('/api/courses').respond(200, testHelpers.courses);
    var vm = create('Teacher');
    $httpBackend.flush();

    vm.askDelete(vm.courses[0]);
    $httpBackend.expectDELETE('/api/courses/1').respond(404, { detail: 'Course with id 1 was not found.' });
    vm.confirmDelete();
    $httpBackend.flush();

    expect(toastService.toasts[0].type).toBe('error');
    expect(toastService.toasts[0].message).toBe('Course with id 1 was not found.');
  });

  it('client-side validation blocks invalid input (edge cases)', function () {
    $httpBackend.expectGET('/api/courses').respond(200, []);
    var vm = create('Teacher');
    $httpBackend.flush();

    vm.openCreate();
    angular.extend(vm.form, { courseCode: 'a!', title: 'ab', credits: 11, capacity: 0 });
    vm.save();                                  // no POST expected

    expect(Object.keys(vm.formErrors).sort())
      .toEqual(['capacity', 'courseCode', 'credits', 'departmentId', 'instructorName', 'startDate', 'title']);
  });

  // ---------- Role-based behaviour ----------

  it('Teacher can manage courses', function () {
    $httpBackend.expectGET('/api/courses').respond(200, []);
    var vm = create('Teacher');
    $httpBackend.flush();
    expect(vm.canManage).toBeTrue();
  });

  it('Student is read only: create, edit and delete do nothing', function () {
    $httpBackend.expectGET('/api/courses').respond(200, testHelpers.courses);
    var vm = create('Student');
    $httpBackend.flush();

    expect(vm.canManage).toBeFalse();
    vm.openCreate();
    vm.openEdit(vm.courses[0]);
    vm.askDelete(vm.courses[0]);
    vm.save();
    vm.confirmDelete();

    expect(vm.form).toBeNull();
    expect(vm.deleting).toBeNull();
    // verifyNoOutstandingRequest (afterEach) proves no POST/PUT/DELETE was sent
  });
});
