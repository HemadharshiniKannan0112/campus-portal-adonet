describe('Courses page view (role-based UI rendering)', function () {
  var $compile, $rootScope, $controller, $httpBackend;

  beforeEach(module('campusPortal', 'testOverrides'));
  beforeEach(inject(function (_$compile_, _$rootScope_, _$controller_, _$httpBackend_) {
    $compile = _$compile_; $rootScope = _$rootScope_; $controller = _$controller_; $httpBackend = _$httpBackend_;
    $httpBackend.whenGET('/api/departments').respond(200, testHelpers.departments);
    $httpBackend.whenGET('/api/courses').respond(200, testHelpers.courses);
  }));

  /** Renders the real courses.html template with CoursesController for the given role. */
  function render(role) {
    testHelpers.signIn(role);
    var scope = $rootScope.$new();
    scope.vm = $controller('CoursesController');
    var element = $compile('<div>' + testHelpers.loadView('courses.html') + '</div>')(scope);
    $httpBackend.flush();
    scope.$digest();
    return element[0];
  }

  it('Teacher view shows Add, Edit and Delete controls', function () {
    var page = render('Teacher');

    expect(page.querySelector('#add-course-button')).not.toBeNull();
    expect(page.querySelector('#read-only-notice')).toBeNull();
    expect(page.querySelectorAll('[data-testid^="edit-"]').length).toBe(2);
    expect(page.querySelectorAll('[data-testid^="delete-"]').length).toBe(2);
    expect(page.querySelector('th.actions-col')).not.toBeNull();
  });

  it('Student view is read only: no Add, Edit or Delete controls', function () {
    var page = render('Student');

    expect(page.querySelectorAll('#courses-table tbody tr').length).toBe(2);   // can still read
    expect(page.querySelector('#add-course-button')).toBeNull();
    expect(page.querySelector('#read-only-notice')).not.toBeNull();
    expect(page.querySelectorAll('[data-testid^="edit-"]').length).toBe(0);
    expect(page.querySelectorAll('[data-testid^="delete-"]').length).toBe(0);
    expect(page.querySelector('th.actions-col')).toBeNull();
  });

  it('shows the API error instead of the table when loading fails', function () {
    $httpBackend.resetExpectations();
    testHelpers.signIn('Student');
    var scope = $rootScope.$new();
    $httpBackend.expectGET('/api/courses').respond(500, { detail: 'Server error' });
    scope.vm = $controller('CoursesController');
    var page = $compile('<div>' + testHelpers.loadView('courses.html') + '</div>')(scope)[0];
    $httpBackend.flush();

    expect(page.querySelector('#courses-error').textContent).toContain('Server error');
    expect(page.querySelector('#courses-table')).toBeNull();
  });
});
