/**
 * apiErrors - turns an $http error response into one readable message.
 * Understands ASP.NET ProblemDetails (title/detail), validation errors and network failures.
 */
(function () {
  'use strict';

  angular.module('campusPortal').factory('apiErrors', apiErrors);

  function apiErrors() {
    return { message: message };

    function message(response, fallback) {
      fallback = fallback || 'Something went wrong. Please try again.';
      if (!response) return fallback;

      if (response.status === -1 || response.status === 0) {
        return 'Cannot reach the server. Please check that the API is running.';
      }

      var data = response.data;
      if (data && typeof data === 'object') {
        if (data.errors && typeof data.errors === 'object') {
          var messages = [];
          Object.keys(data.errors).forEach(function (k) {
            messages = messages.concat(data.errors[k]);
          });
          messages = messages.filter(Boolean);
          if (messages.length) return messages.join(' ');
        }
        if (data.detail) return data.detail;
        if (data.message) return data.message;
        if (data.title) return data.title;
      }
      if (typeof data === 'string' && data.trim() && data.indexOf('<') !== 0) return data;

      switch (response.status) {
        case 401: return 'Your session has expired. Please sign in again.';
        case 403: return 'You do not have permission to perform this action.';
        case 404: return 'The requested record was not found.';
        case 503: return 'The database is not available right now. Please try again shortly.';
        default: return fallback;
      }
    }
  }
})();
