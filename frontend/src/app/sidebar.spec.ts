import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { Sidebar } from './sidebar';
import { AppState } from './core/app-state';
import { AuthService } from './core/auth-service';
import { EditorService } from './core/editor-service';
import { TaskService } from './core/task-service';
import type { TaskList } from './core/models';

const blogId = '11111111-1111-4111-8111-111111111103';

function makeList(id: string, name: string): TaskList {
  return {
    id, userId: 'u1', name, isDefault: false,
    createdAtUtc: '2026-01-01T00:00:00Z', updatedAtUtc: '2026-01-01T00:00:00Z', deletedAtUtc: null,
  };
}

describe('Sidebar list slugs', () => {
  let task: TaskService;
  let router: Router;

  beforeEach(async () => {
    const lists = [makeList(blogId, 'Blog'), makeList('l2', 'Home')];
    const api = {
      deleteList: () => Promise.resolve(),
      updateList: (_id: string, body: { name: string }) =>
        Promise.resolve({ ...makeList(blogId, body.name), isDefault: false }),
      getLists: () => Promise.resolve(lists),
      getTasks: () => Promise.resolve([]),
      getSubtasks: () => Promise.resolve([]),
    } as never;
    task = new TaskService(api);
    task.setActiveUser('u1');
    task.lists.set(lists);

    TestBed.configureTestingModule({
      imports: [Sidebar],
      providers: [
        provideRouter([
          { path: 'lists/:slug', children: [] },
          { path: 'tasks/:filter', children: [] },
        ]),
        Sidebar,
        AppState,
        EditorService,
        { provide: TaskService, useValue: task },
        { provide: AuthService, useValue: { session: signal(null) } },
      ],
    });
    router = TestBed.inject(Router);
  });

  it('renders list links with slugs instead of GUIDs', async () => {
    const fixture = TestBed.createComponent(Sidebar);
    fixture.detectChanges();
    await fixture.whenStable();

    const anchors = Array.from(fixture.nativeElement.querySelectorAll('a.list-nav')) as HTMLAnchorElement[];
    const hrefs = anchors.map(a => a.getAttribute('href'));
    expect(hrefs).toEqual(['/lists/blog', '/lists/home']);
  });

  it('navigates to the new slug after renaming the currently open list', async () => {
    const sidebar = TestBed.inject(Sidebar);
    await router.navigateByUrl('/lists/blog');
    sidebar['editingId'].set(blogId);
    sidebar['draftName'].set('Journal');

    sidebar['commitRename'](blogId);
    await new Promise(resolve => setTimeout(resolve, 0));

    expect(router.url).toBe('/lists/journal');
  });

  it('navigates away when deleting the currently open list', async () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(true);
    const sidebar = TestBed.inject(Sidebar);
    await router.navigateByUrl('/lists/blog');

    sidebar['removeList'](blogId);
    await new Promise(resolve => setTimeout(resolve, 0));

    expect(router.url).toBe('/tasks/all');
    confirmSpy.mockRestore();
  });
});
