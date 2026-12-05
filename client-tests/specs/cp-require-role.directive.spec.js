describe('cp-require-role directive', function () {
  var $compile, $rootScope;

  beforeEach(module('campusPortal', 'testOverrides'));
  beforeEach(inject(function (_$compile_, _$rootScope_) { $compile = _$compile_; $rootScope = _$rootScope_; }));

  function render() {
    var el = $compile('<div><button id="teacher-only" cp-require-role="Teacher">Delete</button>' +
                      '<p id="student-only" cp-require-role="Student">Read only</p></div>')($rootScope.$new());
    $rootScope.$digest();
    return el[0];
  }

  it('renders Teacher-only elements for a Teacher', function () {
    testHelpers.signIn('Teacher');
    var el = render();
    expect(el.querySelector('#teacher-only')).not.toBeNull();
    expect(el.querySelector('#student-only')).toBeNull();
  });

  it('removes Teacher-only elements for a Student', function () {
    testHelpers.signIn('Student');
    var el = render();
    expect(el.querySelector('#teacher-only')).toBeNull();
    expect(el.querySelector('#student-only')).not.toBeNull();
  });

  it('removes the element when the user signs out', function () {
    testHelpers.signIn('Teacher');
    var el = render();
    testHelpers.signOut();
    $rootScope.$digest();
    expect(el.querySelector('#teacher-only')).toBeNull();
  });
});
