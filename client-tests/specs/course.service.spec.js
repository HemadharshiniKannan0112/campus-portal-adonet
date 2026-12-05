describe('courseService ($http calls mocked with $httpBackend)', function () {
  var courseService, $httpBackend;

  beforeEach(module('campusPortal', 'testOverrides'));
  beforeEach(inject(function (_courseService_, _$httpBackend_) {
    courseService = _courseService_; $httpBackend = _$httpBackend_;
  }));
  afterEach(function () {
    $httpBackend.verifyNoOutstandingExpectation();
    $httpBackend.verifyNoOutstandingRequest();
  });

  it('getAll returns the course list from the API', function () {
    $httpBackend.expectGET('/api/courses').respond(200, testHelpers.courses);

    var result;
    courseService.getAll({ search: '', departmentId: '' }).then(function (list) { result = list; });
    $httpBackend.flush();

    expect(result.length).toBe(2);
    expect(result[0].courseCode).toBe('CSE101');
  });

  it('getAll sends search and department filters as query parameters', function () {
    $httpBackend.expectGET('/api/courses?departmentId=1&search=data').respond(200, []);

    courseService.getAll({ search: '  data ', departmentId: '1' });
    $httpBackend.flush();
  });

  it('create, update and delete call POST, PUT and DELETE', function () {
    var course = { courseCode: 'CSE330', title: 'Cloud Computing' };
    $httpBackend.expectPOST('/api/courses', course).respond(201, angular.extend({ courseId: 9 }, course));
    $httpBackend.expectPUT('/api/courses/9', course).respond(200, course);
    $httpBackend.expectDELETE('/api/courses/9').respond(204);

    var created;
    courseService.create(course).then(function (c) { created = c; });
    courseService.update(9, course);
    courseService.remove(9);
    $httpBackend.flush();

    expect(created.courseId).toBe(9);
  });

  it('rejects when the API refuses (Student trying to create: 403)', function () {
    $httpBackend.expectPOST('/api/courses').respond(403);

    var status;
    courseService.create({}).catch(function (r) { status = r.status; });
    $httpBackend.flush();

    expect(status).toBe(403);
  });
});
