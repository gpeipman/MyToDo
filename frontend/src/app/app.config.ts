import { HttpClient, provideHttpClient } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners, provideZonelessChangeDetection } from '@angular/core';
import { provideRouter } from '@angular/router';
import { ApiClient } from './core/api-client';
import { AppState } from './core/app-state';
import { EditorService } from './core/editor-service';
import { AuthService } from './core/auth-service';
import { TaskService } from './core/task-service';
import { getAppSettings } from './app-settings';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideHttpClient(),
    provideRouter(routes),
    { provide: ApiClient, useFactory: (http: HttpClient) => { const api = new ApiClient(http); api.setBaseUrl(getAppSettings().apiUrl); return api; }, deps: [HttpClient] },
    { provide: AuthService, useFactory: (api: ApiClient) => {
      const auth = new AuthService(api);
      api.onUnauthorized(() => auth.markAuthRequired());
      return auth;
    }, deps: [ApiClient] },
    { provide: TaskService, useFactory: (api: ApiClient) => new TaskService(api), deps: [ApiClient] },
    { provide: AppState, useFactory: () => new AppState() },
    { provide: EditorService, useFactory: () => new EditorService() },
  ],
};
