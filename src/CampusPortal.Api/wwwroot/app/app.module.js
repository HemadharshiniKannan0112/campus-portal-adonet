/**
 * Campus Portal - AngularJS single-page application.
 * Talks to the ASP.NET Core Web API under /api (same site, served from wwwroot).
 */
(function () {
  'use strict';

  angular.module('campusPortal', ['ngRoute'])
    .constant('APP_CONFIG', {
      apiBase: '/api',
      edition: 'ADO.NET · AngularJS',
      storageKeys: {
        token: 'campusPortalAdoNet.token',
        user: 'campusPortalAdoNet.user',
        expiresAt: 'campusPortalAdoNet.expiresAt'
      }
    });
})();
