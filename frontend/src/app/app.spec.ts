import { HttpClient, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { App } from './app';
import { getAppSettings } from './app-settings';
import { ApiClient } from './core/api-client';
import { TaskService } from './core/task-service';
import type { TaskItem, TaskList } from './core/models';

function makeTask(): TaskItem {
  return {
    id: 't1', userId: 'u1', listId: 'l1', title: 'Original',
    notes: '', dueAtUtc: null, reminderAtUtc: null,
    isImportant: false, isCompleted: false, completedAtUtc: null,
    myDay: false, position: 0,
    createdAtUtc: '2026-01-01T00:00:00Z', updatedAtUtc: '2026-01-01T00:00:00Z', deletedAtUtc: null,
  };
}

function makeList(id: string, name: string, createdAtUtc = '2026-01-01T00:00:00Z'): TaskList {
  return {
    id, userId: 'u1', name, isDefault: false,
    createdAtUtc, updatedAtUtc: createdAtUtc, deletedAtUtc: null,
  };
}

describe('App', () => {
  it('creates the root component', async () => {
    await TestBed.configureTestingModule({ imports: [App] }).compileComponents();
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('has an API URL configured', () => {
    expect(getAppSettings().apiUrl).toBeTruthy();
  });
});

describe('Classic REST data access', () => {
  let api: ApiClient;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = new ApiClient(TestBed.inject(HttpClient));
    api.setBaseUrl('http://api.test');
    api.setToken('test-token');
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('sends POST /api/auth/login without an Authorization header', async () => {
    api.setToken(null);
    const pending = api.login({ email: 'user@example.com', password: 'Passw0rd!23' });
    const req = http.expectOne('http://api.test/api/auth/login');
    expect(req.request.method).toBe('POST');
    expect(req.request.headers.has('Authorization')).toBe(false);
    expect(req.request.body).toEqual({ email: 'user@example.com', password: 'Passw0rd!23' });
    req.flush({
      accessToken: 'jwt',
      expiresAtUtc: '2027-01-01T00:00:00Z',
      profile: { id: 'u1', email: 'user@example.com', displayName: 'User' },
    });
    const result = await pending;
    expect(result.accessToken).toBe('jwt');
  });

  it('reads lists and tasks with a single GET per resource', async () => {
    const service = new TaskService(api);
    const pending = service.load('u1');

    const lists = http.expectOne('http://api.test/api/lists');
    const tasks = http.expectOne('http://api.test/api/tasks');
    expect(lists.request.method).toBe('GET');
    expect(tasks.request.method).toBe('GET');
    expect(lists.request.headers.get('Authorization')).toBe('Bearer test-token');
    // The server returns lists ordered by name; the UI keeps that order.
    lists.flush([makeList('l2', 'Later', '2026-01-02T00:00:00Z'), makeList('l1', 'Tasks')]);
    tasks.flush([]);
    await pending;

    expect(service.lists().map((list) => list.id)).toEqual(['l2', 'l1']);
    expect(service.tasks().length).toBe(0);
  });

  it('sends one PUT /api/tasks/{id} when saving a task', async () => {
    const service = new TaskService(api);
    service.tasks.set([makeTask()]);

    const pending = service.saveTask('t1', { title: 'Updated title' });
    const req = http.expectOne('http://api.test/api/tasks/t1');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body['title']).toBe('Updated title');
    expect(req.request.body['listId']).toBe('l1');
    req.flush({ ...makeTask(), title: 'Updated title' });
    await pending;

    expect(service.tasks()[0].title).toBe('Updated title');
  });

  it('sends changed listId when moving a task via save', async () => {
    const service = new TaskService(api);
    service.tasks.set([makeTask()]);

    const pending = service.saveTask('t1', { title: 'Original', listId: 'l2' });
    const req = http.expectOne('http://api.test/api/tasks/t1');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body['listId']).toBe('l2');
    req.flush({ ...makeTask(), listId: 'l2' });
    await pending;

    expect(service.tasks()[0].listId).toBe('l2');
  });
});
