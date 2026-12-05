describe('filters', function () {
  var $filter;

  beforeEach(module('campusPortal', 'testOverrides'));
  beforeEach(inject(function (_$filter_) { $filter = _$filter_; }));

  it('cpDate formats ISO dates as "11 Jan 2027"', function () {
    expect($filter('cpDate')('2027-01-11')).toBe('11 Jan 2027');
    expect($filter('cpDate')(null)).toBe('—');
    expect($filter('cpDate')('not-a-date')).toBe('not-a-date');
  });

  it('initials ignores titles such as Dr. and Prof.', function () {
    expect($filter('initials')('Dr. Meera Raman')).toBe('MR');
    expect($filter('initials')('Arjun Kumar')).toBe('AK');
    expect($filter('initials')('')).toBe('');
  });
});
