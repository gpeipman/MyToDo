import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import type { TaskList } from './core/models';
import { AppState } from './core/app-state';
import { AuthService } from './core/auth-service';
import { EditorService } from './core/editor-service';
import { TaskService, compareLists } from './core/task-service';
import { setSignalValue } from './app-adapters';
import { listSlug } from './ui-utils';

@Component({
  selector: 'app-sidebar',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './sidebar.html',
  styleUrl: './sidebar.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Sidebar {
  readonly navigated = output<void>();

  protected readonly task = inject(TaskService);
  protected readonly auth = inject(AuthService);
  protected readonly state = inject(AppState);
  protected readonly editor = inject(EditorService);
  private readonly injector = inject(Injector);
  protected readonly router = inject(Router);

  protected readonly listSlug = listSlug;
  protected readonly adding = signal(false);
  protected readonly newName = signal('');
  protected readonly editingId = signal<string | null>(null);
  protected readonly draftName = signal('');

  private readonly addInput = viewChild<ElementRef<HTMLInputElement>>('addInput');
  private readonly renameInput = viewChild<ElementRef<HTMLInputElement>>('renameInput');

  protected readonly smartViews: ReadonlyArray<{ key: string; label: string; icon: string; link: any[] }> = [
    { key: 'my-day', label: 'My Day', icon: '☀', link: ['/tasks', 'my-day'] },
    { key: 'important', label: 'Important', icon: '★', link: ['/tasks', 'important'] },
    { key: 'planned', label: 'Planned', icon: '▦', link: ['/tasks', 'planned'] },
    { key: 'all', label: 'All Tasks', icon: '☰', link: ['/tasks', 'all'] },
    { key: 'completed', label: 'Completed', icon: '✓', link: ['/tasks', 'completed'] },
  ];

  protected readonly sortedLists = computed(() =>
    [...this.task.lists()]
      .filter((list) => !list.deletedAtUtc)
      .sort(compareLists),
  );

  protected readonly searchValue = computed(() => {
    const value = this.state.search();
    return typeof value === 'string' ? value : '';
  });

  protected readonly profile = computed(() => {
    const session = this.auth.session();
    if (!session) return null;
    const name = session.displayName || session.email || 'User';
    const email = session.email || '';
    const initials =
      name
        .trim()
        .split(/\s+/)
        .map((part) => part[0])
        .slice(0, 2)
        .join('')
        .toUpperCase() || '?';
    return { name, email, initials };
  });

  protected onSearch(event: Event): void {
    setSignalValue(this.state.search, this.inputValue(event));
  }

  protected readonly counts = computed(() => {
    const result: Record<string, number> = {
      'my-day': 0,
      important: 0,
      planned: 0,
      all: 0,
      completed: 0,
    };
    const tasks = this.task.tasks().filter((task) => !task.deletedAtUtc);
    const active = tasks.filter((task) => !task.isCompleted);
    result['all'] = active.length;
    result['completed'] = tasks.length - active.length;
    result['my-day'] = active.filter((task) => task.myDay).length;
    result['important'] = active.filter((task) => task.isImportant).length;
    result['planned'] = active.filter((task) => !!task.dueAtUtc).length;
    for (const list of this.task.lists()) {
      if (!list.deletedAtUtc) result[`list:${list.id}`] = active.filter((task) => task.listId === list.id).length;
    }
    return result;
  });

  protected onNavigate(): void {
    this.navigated.emit();
  }

  protected signOut(): void {
    this.auth.signOut();
    this.editor.close();
    this.navigated.emit();
    void this.router.navigate(['/login']);
  }

  protected toggleAdd(): void {
    const opening = !this.adding();
    this.adding.set(opening);
    if (opening) {
      this.newName.set('');
      afterNextRender(() => this.addInput()?.nativeElement.focus(), { injector: this.injector });
    }
  }

  protected onNewName(event: Event): void {
    this.newName.set(this.inputValue(event));
  }

  protected addList(): void {
    const name = this.newName().trim();
    if (!name) return;
    void this.task.createList(name);
    this.newName.set('');
    this.adding.set(false);
  }

  protected rename(list: TaskList): void {
    this.editingId.set(list.id);
    this.draftName.set(list.name);
    afterNextRender(() => this.renameInput()?.nativeElement.select(), { injector: this.injector });
  }

  protected onDraftName(event: Event): void {
    this.draftName.set(this.inputValue(event));
  }

  protected commitRename(id: string): void {
    const name = this.draftName().trim();
    if (name && this.editingId() === id) {
      const previousSlug = listSlug(this.task.lists().find(list => list.id === id)?.name ?? '');
      void this.task.renameList(id, name).then((updated) => {
        if (previousSlug && this.isListUrl(previousSlug)) {
          void this.router.navigate(['/lists', listSlug(updated.name)]);
        }
      });
    }
    this.editingId.set(null);
  }

  protected cancelRename(): void {
    this.editingId.set(null);
  }

  protected makeDefault(id: string): void {
    void this.task.setDefaultList(id);
  }

  protected removeList(id: string): void {
    if (!window.confirm('Delete this list? Tasks in it are not deleted, but will become unassigned.')) return;
    const slug = listSlug(this.task.lists().find(list => list.id === id)?.name ?? '');
    void this.task.deleteList(id);
    if (slug && this.isListUrl(slug)) {
      void this.router.navigate(['/tasks', 'all']);
    }
  }

  protected count(key: string): number {
    return this.counts()[key] ?? 0;
  }

  private isListUrl(slug: string): boolean {
    const segments = this.router.url.split('?')[0].split('/');
    return segments[1] === 'lists' && decodeURIComponent(segments[2] ?? '') === slug;
  }

  private inputValue(event: Event): string {
    return event.target instanceof HTMLInputElement ? event.target.value : '';
  }
}
