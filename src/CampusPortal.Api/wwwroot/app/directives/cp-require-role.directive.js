/**
 * cp-require-role="Teacher"  - role-based UI rendering.
 * Works like ng-if: the element is only added to the page when the signed-in user has the role.
 * Students therefore never see Add / Edit / Delete controls. (The API enforces the same rule
 * with [Authorize(Roles = "Teacher")], so hiding buttons is usability, not the security boundary.)
 */
(function () {
  'use strict';

  angular.module('campusPortal').directive('cpRequireRole', cpRequireRole);

  cpRequireRole.$inject = ['$animate', 'sessionService'];
  function cpRequireRole($animate, sessionService) {
    return {
      restrict: 'A',
      multiElement: true,
      transclude: 'element',
      priority: 600,
      terminal: true,
      link: function (scope, $element, attrs, ctrl, $transclude) {
        var block = null;
        var childScope = null;

        scope.$watch(function () {
          return sessionService.hasRole(attrs.cpRequireRole);
        }, function (allowed) {
          if (allowed && !childScope) {
            $transclude(function (clone, newScope) {
              childScope = newScope;
              block = clone;
              $animate.enter(clone, $element.parent(), $element);
            });
          } else if (!allowed && childScope) {
            childScope.$destroy();
            childScope = null;
            $animate.leave(block);
            block = null;
          }
        });
      }
    };
  }
})();
