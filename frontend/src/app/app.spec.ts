import { HttpClient, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { App } from './app';
import { getAppSettings } from './app-settings';
import { ApiClient } from './core/api-client';
import { TaskService } from './core/task-service';
import type { Subtask, TaskItem, TaskList } from './core/models';

function makeTask(overrides: Partial<TaskItem> = {}): TaskItem {
  return {
    id: 't1', userId: 'u1', listId: 'l1', title: 'Original',
    notes: '', dueAtUtc: null, reminderAtUtc: null,
    isImportant: false, isCompleted: false, completedAtUtc: null,
    myDay: false, position: 0,
    createdAtUtc: '2026-01-01T00:00:00Z', updatedAtUtc: '2026-01-01T00:00:00Z', deletedAtUtc: null,
    ...overrides,
  };
}

function makeList(id: string, name: string, createdAtUtc = '2026-01-01T00:00:00Z', overrides: Partial<TaskList> = {}): TaskList {
  return {
    id, userId: 'u1', name, isDefault: false,
    createdAtUtc, updatedAtUtc: createdAtUtc, deletedAtUtc: null,
    ...overrides,
  };
}

function makeSubtask(overrides: Partial<Subtask> = {}): Subtask {
  return {
    id: 's1', userId: 'u1', taskId: 't1', title: 'Step', isCompleted: false, position: 0,
    createdAtUtc: '2026-01-01T00:00:00Z', updatedAtUtc: '2026-01-01T00:00:00Z', deletedAtUtc: null,
    ...overrides,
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

  it('reads lists, tasks and subtasks with a single GET per resource on load', async () => {
    const service = new TaskService(api);
    const pending = service.load('u1');

    const lists = http.expectOne('http://api.test/api/lists');
    const tasks = http.expectOne('http://api.test/api/tasks');
    const subtasks = http.expectOne('http://api.test/api/subtasks');
    expect(lists.request.method).toBe('GET');
    expect(tasks.request.method).toBe('GET');
    expect(subtasks.request.method).toBe('GET');
    expect(lists.request.headers.get('Authorization')).toBe('Bearer test-token');
    lists.flush([makeList('l2', 'Later', '2026-01-02T00:00:00Z'), makeList('l1', 'Tasks')]);
    tasks.flush([makeTask()]);
    subtasks.flush([makeSubtask()]);
    await pending;

    expect(service.lists().map((list) => list.id)).toEqual(['l2', 'l1']);
    expect(service.tasks().length).toBe(1);
    expect(service.subtasks().length).toBe(1);
  });

  it('sends one PUT /api/tasks/{id} when saving a task', async () => {
    const service = new TaskService(api);
    service.tasks.set([makeTask()]);

    const pending = service.saveTask('t1', { title: 'Updated title' });
    const req = http.expectOne('http://api.test/api/tasks/t1');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body['title']).toBe('Updated title');
    expect(req.request.body['listId']).toBe('l1');
    req.flush({ ...makeTask(), title: 'Updated title', updatedAtUtc: '2026-01-01T01:00:00Z' });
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

  it('applies delta refresh changes (created/updated/deleted) without full reload', async () => {
    const service = new TaskService(api);
    const load = service.load('u1');
    http.expectOne('http://api.test/api/lists').flush([makeList('l1', 'Tasks')]);
    http.expectOne('http://api.test/api/tasks').flush([makeTask({ id: 't1', title: 'Old', updatedAtUtc: '2026-01-01T00:00:00Z' })]);
    http.expectOne('http://api.test/api/subtasks').flush([makeSubtask({ id: 's1', taskId: 't1', title: 'Step', updatedAtUtc: '2026-01-01T00:00:00Z' })]);
    await load;

    const refresh = service.refresh({ delta: true, requestedAtMs: Date.parse('2026-01-01T00:05:00Z') });
    await new Promise(r => setTimeout(r, 0));
    const pending = http.match(() => true).map(r => r.request.method + ' ' + r.request.urlWithParams);
    console.log('PENDING=' + JSON.stringify(pending));
    const listsReq = http.expectOne((r) => r.url.startsWith('http://api.test/api/lists'));
    const tasksReq = http.expectOne((r) => r.url.startsWith('http://api.test/api/tasks'));
    const subtasksReq = http.expectOne((r) => r.url.startsWith('http://api.test/api/subtasks'));
    expect(new URL(listsReq.request.urlWithParams).searchParams.get('changedSinceUtc')).toBeTruthy();
    expect(new URL(tasksReq.request.urlWithParams).searchParams.get('changedSinceUtc')).toBeTruthy();
    expect(new URL(subtasksReq.request.urlWithParams).searchParams.get('changedSinceUtc')).toBeTruthy();

    listsReq.flush([makeList('l2', 'New list', '2026-01-01T00:05:00Z', { updatedAtUtc: '2026-01-01T00:05:00Z' })]);
    tasksReq.flush([
      makeTask({ id: 't1', title: 'Updated from other device', updatedAtUtc: '2026-01-01T00:06:00Z' }),
      makeTask({ id: 't2', title: 'Created elsewhere', updatedAtUtc: '2026-01-01T00:06:00Z' }),
      makeTask({ id: 't3', title: 'Deleted elsewhere', updatedAtUtc: '2026-01-01T00:06:00Z', deletedAtUtc: '2026-01-01T00:06:00Z' }),
    ]);
    subtasksReq.flush([
      makeSubtask({ id: 's1', taskId: 't1', title: 'Updated step', updatedAtUtc: '2026-01-01T00:06:00Z' }),
      makeSubtask({ id: 's2', taskId: 't2', title: 'New step', updatedAtUtc: '2026-01-01T00:06:00Z' }),
      makeSubtask({ id: 's3', taskId: 't1', title: 'Deleted step', updatedAtUtc: '2026-01-01T00:06:00Z', deletedAtUtc: '2026-01-01T00:06:00Z' }),
    ]);
    await refresh;

    expect(service.lists().map(l => l.id).sort()).toEqual(['l1', 'l2']);
    expect(service.tasks().find(t => t.id === 't1')?.title).toBe('Updated from other device');
    expect(service.tasks().some(t => t.id === 't2')).toBe(true);
    expect(service.tasks().some(t => t.id === 't3')).toBe(false);
    expect(service.subtasks().find(s => s.id === 's1')?.title).toBe('Updated step');
    expect(service.subtasks().some(s => s.id === 's2')).toBe(true);
    expect(service.subtasks().some(s => s.id === 's3')).toBe(false);
  });

  it('keeps UI state and surfaces error when refresh fails', async () => {
    const service = new TaskService(api);
    const load = service.load('u1');
    http.expectOne('http://api.test/api/lists').flush([makeList('l1', 'Tasks')]);
    http.expectOne('http://api.test/api/tasks').flush([makeTask({ id: 't1', title: 'Keep me' })]);
    http.expectOne('http://api.test/api/subtasks').flush([]);
    await load;

    const refresh = service.refresh({ delta: true, requestedAtMs: Date.parse('2026-01-01T00:05:00Z') });
    await new Promise(r => setTimeout(r, 0));
    const pending = http.match(() => true).map(r => r.request.method + ' ' + r.request.urlWithParams);
    console.log('PENDING=' + JSON.stringify(pending));
    const listsReq = http.expectOne((r) => r.url.startsWith('http://api.test/api/lists'));
    const tasksReq = http.expectOne((r) => r.url.startsWith('http://api.test/api/tasks'));
    const subtasksReq = http.expectOne((r) => r.url.startsWith('http://api.test/api/subtasks'));
    listsReq.flush('boom', { status: 500, statusText: 'Server Error' });
    tasksReq.flush([]);
    subtasksReq.flush([]);
    await expect(refresh).rejects.toBeTruthy();

    expect(service.tasks()[0].title).toBe('Keep me');
    expect(service.lists()[0].name).toBe('Tasks');
    expect(service.error()).toBeTruthy();
  });

  it('prevents overlapping refresh requests', async () => {
    const service = new TaskService(api);
    const load = service.load('u1');
    http.expectOne('http://api.test/api/lists').flush([makeList('l1', 'Tasks')]);
    http.expectOne('http://api.test/api/tasks').flush([makeTask()]);
    http.expectOne('http://api.test/api/subtasks').flush([]);
    await load;

    const p1 = service.refresh({ delta: true, requestedAtMs: Date.parse('2026-01-01T00:05:00Z') });
    const p2 = service.refresh({ delta: true, requestedAtMs: Date.parse('2026-01-01T00:05:10Z') });

    // Only one in-flight set of requests should exist.
    const listsReq = http.expectOne((r) => r.url.startsWith('http://api.test/api/lists'));
    const tasksReq = http.expectOne((r) => r.url.startsWith('http://api.test/api/tasks'));
    const subtasksReq = http.expectOne((r) => r.url.startsWith('http://api.test/api/subtasks'));
    listsReq.flush([]);
    tasksReq.flush([]);
    subtasksReq.flush([]);
    await Promise.all([p1, p2]);

    http.expectNone((r) => r.url.startsWith('http://api.test/api/lists'));
  });

  it('uses an overlap window for changedSinceUtc timestamps', async () => {
    const service = new TaskService(api);
    service.setActiveUser('u1');
    const initial = service.refresh({ requestedAtMs: Date.parse('2026-01-01T00:10:00Z') });
    http.expectOne((r) => r.url.startsWith('http://api.test/api/lists')).flush([]);
    http.expectOne((r) => r.url.startsWith('http://api.test/api/tasks')).flush([]);
    http.expectOne((r) => r.url.startsWith('http://api.test/api/subtasks')).flush([]);
    await initial;

    const requestMs = Date.parse('2026-01-01T00:11:00Z');
    const refresh = service.refresh({ delta: true, requestedAtMs: requestMs });
    const listsReq = http.expectOne((r) => r.url.startsWith('http://api.test/api/lists'));
    const tasksReq = http.expectOne((r) => r.url.startsWith('http://api.test/api/tasks'));
    const subtasksReq = http.expectOne((r) => r.url.startsWith('http://api.test/api/subtasks'));

    const expected = new Date(Date.parse('2026-01-01T00:10:00Z') - 2000).toISOString(); // overlap from last successful sync
    expect(new URL(listsReq.request.urlWithParams).searchParams.get('changedSinceUtc')).toBe(expected);
    expect(new URL(tasksReq.request.urlWithParams).searchParams.get('changedSinceUtc')).toBe(expected);
    expect(new URL(subtasksReq.request.urlWithParams).searchParams.get('changedSinceUtc')).toBe(expected);

    listsReq.flush([]); tasksReq.flush([]); subtasksReq.flush([]);
    await refresh;
  });

  it('does not let older refresh payload overwrite a newer locally saved task', async () => {
    const service = new TaskService(api);
    const load = service.load('u1');
    http.expectOne('http://api.test/api/lists').flush([makeList('l1', 'Tasks')]);
    http.expectOne('http://api.test/api/tasks').flush([makeTask({ id: 't1', title: 'Server old', updatedAtUtc: '2026-01-01T00:00:00Z' })]);
    http.expectOne('http://api.test/api/subtasks').flush([]);
    await load;

    const save = service.saveTask('t1', { title: 'Local newer' });
    const saveReq = http.expectOne('http://api.test/api/tasks/t1');
    saveReq.flush(makeTask({ id: 't1', title: 'Local newer', updatedAtUtc: '2026-01-01T00:10:00Z' }));
    await save;

    const refresh = service.refresh({ delta: true, requestedAtMs: Date.parse('2026-01-01T00:05:00Z') });
    http.expectOne((r) => r.url.startsWith('http://api.test/api/lists')).flush([]);
    http.expectOne((r) => r.url.startsWith('http://api.test/api/tasks')).flush([makeTask({ id: 't1', title: 'Server stale', updatedAtUtc: '2026-01-01T00:01:00Z' })]);
    http.expectOne((r) => r.url.startsWith('http://api.test/api/subtasks')).flush([]);
    await refresh;

    expect(service.tasks()[0].title).toBe('Local newer');
  });

  it('handles delta refresh with no changes', async () => {
    const service = new TaskService(api);
    const load = service.load('u1');
    http.expectOne('http://api.test/api/lists').flush([makeList('l1', 'Tasks')]);
    http.expectOne('http://api.test/api/tasks').flush([makeTask({ id: 't1', title: 'Same' })]);
    http.expectOne('http://api.test/api/subtasks').flush([makeSubtask({ id: 's1', title: 'Same step' })]);
    await load;

    const refresh = service.refresh({ delta: true, requestedAtMs: Date.parse('2026-01-01T00:05:00Z') });
    http.expectOne((r) => r.url.startsWith('http://api.test/api/lists')).flush([]);
    http.expectOne((r) => r.url.startsWith('http://api.test/api/tasks')).flush([]);
    http.expectOne((r) => r.url.startsWith('http://api.test/api/subtasks')).flush([]);
    await refresh;

    expect(service.lists().length).toBe(1);
    expect(service.tasks()[0].title).toBe('Same');
    expect(service.subtasks()[0].title).toBe('Same step');
  });
});

