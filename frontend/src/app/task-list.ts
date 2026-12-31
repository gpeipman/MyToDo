import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import type { TaskItem } from './core/models';
import { AppState } from './core/app-state';
import { EditorService } from './core/editor-service';
import { TaskService, compareLists } from './core/task-service';
import { setSignalValue, sortOf, viewOf } from './app-adapters';
import {
  formatDateTime,
  formatDue,
  fromLocalInputs,
  listSlug,
  todayInputDate,
} from './ui-utils';

@Component({
  selector: 'app-task-list',
  imports: [],
  templateUrl: './task-list.html',
  styleUrl: './task-list.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskList {
  protected readonly state = inject(AppState);
  protected readonly task = inject(TaskService);
  protected readonly editor = inject(EditorService);
  private readonly route = inject(ActivatedRoute);
  private readonly paramMap = toSignal(this.route.paramMap, { initialValue: this.route.snapshot.paramMap });

  protected readonly addTitle = signal('');
  private readonly busyIds = signal<ReadonlySet<string>>(new Set<string>());
  protected readonly draggingId = signal<string | null>(null);
  protected readonly dragOverId = signal<string | null>(null);

  protected readonly view = computed(() => {
    const params = this.paramMap();
    const slug = params.get('slug');
    if (slug) {
      const list = this.lists().find((item) => listSlug(item.name) === slug);
      return list ? ({ listId: list.id } as const) : 'all';
    }
    return viewOf(params.get('filter') ?? 'all');
  });
  protected readonly selectedListId = computed(() => {
    const view = this.view();
    return typeof view === 'object' ? view.listId : null;
  });
  protected readonly searchTerm = computed(() => {
    const value = this.state.search();
    return typeof value === 'string' ? value.trim().toLowerCase() : '';
  });
  protected readonly sortMode = computed(() => sortOf(this.state.sort()));
  protected readonly searchValue = computed(() => {
    const value = this.state.search();
    return typeof value === 'string' ? value : '';
  });

  protected readonly lists = computed(() =>
    [...this.task.lists()]
      .filter((list) => !list.deletedAtUtc)
      .sort(compareLists),
  );

  protected readonly defaultListId = computed(
    () => this.lists().find((list) => list.isDefault)?.id ?? this.lists()[0]?.id ?? null,
  );

  protected readonly headerTitle = computed(() => {
    const view = this.view();
    if (typeof view === 'object') {
      return this.lists().find((list) => list.id === view.listId)?.name ?? 'List';
    }
    switch (view) {
      case 'my-day':
        return 'My Day';
      case 'important':
        return 'Important';
      case 'planned':
        return 'Planned';
      case 'completed':
        return 'Completed';
      default:
        return 'All Tasks';
    }
  });

  protected readonly headerDetail = computed(() => {
    const active = this.activeTasks().length;
    const done = this.completedTasks().length;
    if (this.searchTerm()) return `${active + done} matching task${active + done === 1 ? '' : 's'}`;
    return done ? `${active} active · ${done} completed` : `${active} active task${active === 1 ? '' : 's'}`;
  });

  protected readonly progress = computed(() => {
    const map = new Map<string, { done: number; total: number }>();
    for (const step of this.task.subtasks()) {
      if (step.deletedAtUtc) continue;
      const entry = map.get(step.taskId) ?? { done: 0, total: 0 };
      entry.total += 1;
      if (step.isCompleted) entry.done += 1;
      map.set(step.taskId, entry);
    }
    return map;
  });

  protected readonly filteredTasks = computed(() => {
    const view = this.view();
    const term = this.searchTerm();
    const activeUserId = this.state.activeUserId();
    return this.task.tasks().filter((task) => {
      if (task.deletedAtUtc) return false;
      if (activeUserId && task.userId && task.userId !== activeUserId) return false;
      if (term && !`${task.title} ${task.notes}`.toLowerCase().includes(term)) return false;
      const completed = !!task.isCompleted;
      if (typeof view === 'object') return task.listId === view.listId;
      switch (view) {
        case 'my-day':
          return !completed && !!task.myDay;
        case 'important':
          return !completed && !!task.isImportant;
        case 'planned':
          return !completed && !!task.dueAtUtc;
        case 'completed':
          return completed;
        default:
          return !completed;
      }
    });
  });

  protected readonly activeTasks = computed(() => this.sortTasks(this.filteredTasks().filter((task) => !task.isCompleted)));
  protected readonly completedTasks = computed(() => this.sortTasks(this.filteredTasks().filter((task) => task.isCompleted)));

  protected onAddInput(event: Event): void {
    this.addTitle.set(this.inputValue(event));
  }

  protected addTask(): void {
    const title = this.addTitle().trim();
    if (!title) return;
    const listId = this.selectedListId() ?? this.ensureListId();
    if (!listId) return;
    const view = this.view();
    const input: Record<string, unknown> = { listId, title };
    if (typeof view !== 'object') {
      if (view === 'my-day') input['myDay'] = true;
      if (view === 'important') input['isImportant'] = true;
      if (view === 'planned') input['dueAtUtc'] = fromLocalInputs(todayInputDate());
    }
    void this.task.createTask(input as never);
    this.addTitle.set('');
  }

  protected onSort(event: Event): void {
    const value = event.target instanceof HTMLSelectElement ? event.target.value : 'my-order';
    setSignalValue(this.state.sort, value);
  }

  protected isBusy(id: string): boolean {
    return this.busyIds().has(id);
  }

  protected progressFor(id: string): { done: number; total: number } {
    return this.progress().get(id) ?? { done: 0, total: 0 };
  }

  protected isPartial(id: string): boolean {
    const value = this.progressFor(id);
    return value.total > 0 && value.done > 0 && value.done < value.total;
  }

  protected toggleComplete(task: TaskItem): void {
    this.runBusy(task.id, () => this.task.setCompleted(task.id, !task.isCompleted));
  }

  protected toggleImportant(task: TaskItem): void {
    this.runBusy(task.id, () => this.task.updateTask(task.id, { isImportant: !task.isImportant } as never));
  }

  protected toggleMyDay(task: TaskItem): void {
    this.runBusy(task.id, () => this.task.toggleMyDay(task.id));
  }

  protected remove(task: TaskItem): void {
    if (!window.confirm('Delete this task?')) return;
    this.runBusy(task.id, () => this.task.deleteTask(task.id));
  }

  protected open(task: TaskItem): void {
    this.editor.open(task);
  }

  protected dueLabel(task: TaskItem): string {
    return formatDue(task.dueAtUtc);
  }

  protected reminderLabel(task: TaskItem): string {
    return formatDateTime(task.reminderAtUtc);
  }

  protected canReorder(): boolean {
    // Reordering is meaningful in manual "My order" mode. Limit to views where the
    // visible active list represents the full ordering scope (all tasks or a specific list).
    const view = this.view();
    const isFullScope = view === 'all' || typeof view === 'object';
    return this.sortMode() === 'my-order' && isFullScope;
  }

  protected onDragStart(event: DragEvent, task: TaskItem): void {
    if (!this.canReorder() || this.isBusy(task.id)) {
      event.preventDefault();
      return;
    }
    this.draggingId.set(task.id);
    if (event.dataTransfer) {
      event.dataTransfer.effectAllowed = 'move';
      event.dataTransfer.setData('text/plain', task.id);
    }
  }

  protected onDragOver(event: DragEvent, task: TaskItem): void {
    if (!this.canReorder()) return;
    const dragging = this.draggingId();
    if (!dragging || dragging === task.id) return;
    event.preventDefault();
    if (event.dataTransfer) event.dataTransfer.dropEffect = 'move';
    this.dragOverId.set(task.id);
  }

  protected onDragLeave(task: TaskItem): void {
    if (this.dragOverId() === task.id) this.dragOverId.set(null);
  }

  protected onDrop(event: DragEvent, target: TaskItem): void {
    event.preventDefault();
    const dragging = this.draggingId();
    this.dragOverId.set(null);
    this.draggingId.set(null);
    if (!dragging || dragging === target.id || !this.canReorder()) return;

    const items = this.activeTasks();
    const from = items.findIndex((t) => t.id === dragging);
    const to = items.findIndex((t) => t.id === target.id);
    if (from < 0 || to < 0) return;

    const reordered = [...items];
    const [moved] = reordered.splice(from, 1);
    reordered.splice(to, 0, moved);
    void this.task.reorderTasks(reordered.map((t) => t.id));
  }

  protected onDragEnd(): void {
    this.draggingId.set(null);
    this.dragOverId.set(null);
  }

  protected isOverdue(task: TaskItem): boolean {
    if (!task.dueAtUtc || task.isCompleted) return false;
    const due = new Date(task.dueAtUtc);
    if (Number.isNaN(due.getTime())) return false;
    const today = new Date();
    return due.getTime() < new Date(today.getFullYear(), today.getMonth(), today.getDate()).getTime();
  }

  private ensureListId(): string | null {
    return this.defaultListId() ?? this.lists()[0]?.id ?? null;
  }

  private runBusy(id: string, work: () => void | Promise<unknown>): void {
    this.busyIds.update((ids) => new Set(ids).add(id));
    Promise.resolve()
      .then(() => work())
      .catch(() => undefined)
      .finally(() => {
        this.busyIds.update((ids) => {
          const next = new Set(ids);
          next.delete(id);
          return next;
        });
      });
  }

  private sortTasks(items: TaskItem[]): TaskItem[] {
    const sorted = [...items];
    switch (this.sortMode()) {
      case 'due-date':
        sorted.sort((a, b) => {
          if (!a.dueAtUtc) return 1;
          if (!b.dueAtUtc) return -1;
          return a.dueAtUtc.localeCompare(b.dueAtUtc) || a.title.localeCompare(b.title);
        });
        break;
      case 'alphabetical':
        sorted.sort((a, b) => a.title.localeCompare(b.title));
        break;
      case 'created':
        sorted.sort((a, b) => (b.createdAtUtc ?? '').localeCompare(a.createdAtUtc ?? ''));
        break;
      case 'importance':
        sorted.sort(
          (a, b) => Number(!!b.isImportant) - Number(!!a.isImportant) || a.position - b.position,
        );
        break;
      default:
        sorted.sort((a, b) => a.position - b.position || (a.createdAtUtc ?? '').localeCompare(b.createdAtUtc ?? ''));
    }
    return sorted;
  }

  private inputValue(event: Event): string {
    return event.target instanceof HTMLInputElement ? event.target.value : '';
  }
}
