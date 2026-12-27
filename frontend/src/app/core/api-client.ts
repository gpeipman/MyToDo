import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import type { AuthResponse } from './models';

export class ApiError extends Error {
  readonly status: number;
  readonly body: unknown;
  constructor(status: number, message: string, body: unknown) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.body = body;
  }
}

/**
 * Thin, classic REST client: every method performs exactly one HTTP request against
 * the configured API. No local database, queue, polling or background sync.
 */
export class ApiClient {
  private baseUrl = 'http://localhost:5088';
  private token: string | null = null;
  private tokenRefreshedHandler: ((token: string, expiresAtUtc: string | null) => void) | null = null;
  private unauthorizedHandler: (() => void) | null = null;

  constructor(private readonly http: HttpClient) {}

  setBaseUrl(url: string): void { this.baseUrl = url.replace(/\/+$/, ''); }
  getBaseUrl(): string { return this.baseUrl; }
  setToken(token: string | null): void { this.token = token; }
  getToken(): string | null { return this.token; }
  onTokenRefreshed(handler: ((token: string, expiresAtUtc: string | null) => void) | null): void { this.tokenRefreshedHandler = handler; }
  onUnauthorized(handler: (() => void) | null): void { this.unauthorizedHandler = handler; }

  register(input: { email: string; password: string; displayName: string }): Promise<AuthResponse> {
    return this.request<AuthResponse>('POST', '/api/auth/register', input, false);
  }
  login(input: { email: string; password: string }): Promise<AuthResponse> {
    return this.request<AuthResponse>('POST', '/api/auth/login', input, false);
  }

  getLists(params?: { changedSinceUtc?: string }): Promise<any[]> {
    const q = new URLSearchParams();
    if (params?.changedSinceUtc) q.set('changedSinceUtc', params.changedSinceUtc);
    const suffix = q.toString() ? `?${q}` : '';
    return this.request<any[]>('GET', `/api/lists${suffix}`);
  }
  createList(body: any): Promise<any> { return this.request<any>('POST', '/api/lists', body); }
  updateList(id: string, body: any): Promise<any> { return this.request<any>('PUT', `/api/lists/${id}`, body); }
  deleteList(id: string): Promise<void> { return this.request<void>('DELETE', `/api/lists/${id}`); }

  getTasks(params?: { listId?: string; view?: string; search?: string; sort?: string; changedSinceUtc?: string }): Promise<any[]> {
    const q = new URLSearchParams();
    if (params?.listId) q.set('listId', params.listId);
    if (params?.view) q.set('view', params.view);
    if (params?.search) q.set('search', params.search);
    if (params?.sort) q.set('sort', params.sort);
    if (params?.changedSinceUtc) q.set('changedSinceUtc', params.changedSinceUtc);
    const suffix = q.toString() ? `?${q}` : '';
    return this.request<any[]>('GET', `/api/tasks${suffix}`);
  }
  createTask(body: any): Promise<any> { return this.request<any>('POST', '/api/tasks', body); }
  updateTask(id: string, body: any): Promise<any> { return this.request<any>('PUT', `/api/tasks/${id}`, body); }
  deleteTask(id: string): Promise<void> { return this.request<void>('DELETE', `/api/tasks/${id}`); }
  completeTask(id: string): Promise<any> { return this.request<any>('POST', `/api/tasks/${id}/complete`, {}); }
  reopenTask(id: string): Promise<any> { return this.request<any>('POST', `/api/tasks/${id}/reopen`, {}); }
  moveTask(id: string, listId: string): Promise<any> { return this.request<any>('POST', `/api/tasks/${id}/move`, { listId }); }

  getSubtasks(params?: { changedSinceUtc?: string }): Promise<any[]> {
    const q = new URLSearchParams();
    if (params?.changedSinceUtc) q.set('changedSinceUtc', params.changedSinceUtc);
    const suffix = q.toString() ? `?${q}` : '';
    return this.request<any[]>('GET', `/api/subtasks${suffix}`);
  }
  addStep(taskId: string, body: any): Promise<any> { return this.request<any>('POST', `/api/tasks/${taskId}/steps`, body); }
  updateStep(taskId: string, stepId: string, body: any): Promise<any> { return this.request<any>('PUT', `/api/tasks/${taskId}/steps/${stepId}`, body); }
  deleteStep(taskId: string, stepId: string): Promise<void> { return this.request<void>('DELETE', `/api/tasks/${taskId}/steps/${stepId}`); }

  private async request<T>(
    method: 'GET' | 'POST' | 'PUT' | 'DELETE',
    path: string,
    body?: unknown,
    requireAuth = true,
  ): Promise<T> {
    let headers = new HttpHeaders({ Accept: 'application/json' });
    if (body !== undefined) headers = headers.set('Content-Type', 'application/json');
    if (requireAuth) {
      if (!this.token) throw new ApiError(401, 'Not authenticated', null);
      headers = headers.set('Authorization', `Bearer ${this.token}`);
    }

    try {
      const response = await firstValueFrom(
        this.http.request<T>(method, `${this.baseUrl}${path}`, {
          headers,
          body,
          observe: 'response',
          responseType: 'json',
        }),
      );
      const refreshedToken = response.headers.get('X-Access-Token');
      if (refreshedToken) {
        const refreshedExpiry = response.headers.get('X-Access-Token-Expires-At');
        this.token = refreshedToken;
        this.tokenRefreshedHandler?.(refreshedToken, refreshedExpiry);
      }
      return response.body as T;
    } catch (err) {
      if (err instanceof HttpErrorResponse) {
        if (err.status === 401 && requireAuth) this.unauthorizedHandler?.();
        throw new ApiError(err.status, this.messageForStatus(err.status, err.error), err.error);
      }
      throw new ApiError(0, err instanceof Error ? err.message : 'Network error', null);
    }
  }

  private messageForStatus(status: number, body: unknown): string {
    if (status === 401) return 'Authentication required';
    if (status === 403) return 'Access denied';
    if (status === 404) return 'Not found';
    if (status >= 500) return 'Server error';
    if (body && typeof body === 'object') {
      const maybe = body as { message?: unknown; title?: unknown; error?: unknown };
      if (typeof maybe.message === 'string') return maybe.message;
      if (typeof maybe.title === 'string') return maybe.title;
      if (typeof maybe.error === 'string') return maybe.error;
    }
    if (typeof body === 'string' && body) return body;
    return `Request failed (${status})`;
  }
}
