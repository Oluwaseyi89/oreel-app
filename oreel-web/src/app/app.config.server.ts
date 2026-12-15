import { mergeApplicationConfig, ApplicationConfig } from '@angular/core';
import { provideServerRendering, withRoutes } from '@angular/ssr';
import { appConfig } from './app.config';
import { serverRoutes } from './app.routes.server';
import { API_ORIGIN } from './core/api/api-origin';

const serverConfig: ApplicationConfig = {
  providers: [
    provideServerRendering(withRoutes(serverRoutes)),
    // During server rendering /api calls go straight to oreel-api.
    { provide: API_ORIGIN, useFactory: () => process.env['OREEL_API_URL'] ?? 'http://localhost:5080' },
  ],
};

export const config = mergeApplicationConfig(appConfig, serverConfig);
