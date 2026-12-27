import { signal } from '@angular/core';
import { ApiClient, ApiError } from './api-client';
import type { Subtask, TaskItem, TaskList } from './models';

export interface CreateTaskInput {
  listId: string;
  title: string;
  notes?: string;
  dueAtUtc?: string | null;
  reminderAtUtc?: string | null;
  isImportant?: boolean;
  myDay?: boolean;
  position?: number;

}

export interface TaskServiceSyncOptions {
  /** When true, perform a delta refresh using changedSinceUtc from the last successful refresh. */
  delta?: boolean;
  /** When provided (milliseconds), ignore responses older than the latest applied refresh. */
  requestedAtMs?: number;
}

function normalizeTask(raw: any): TaskItem {
  return {
    id: raw.id, userId: raw.userId ?? '', listId: raw.listId ?? '', title: raw.title ?? '', notes: raw.notes ?? '',
    dueAtUtc: raw.dueAtUtc ?? null, reminderAtUtc: raw.reminderAtUtc ?? null,
    isImportant: !!raw.isImportant, isCompleted: !!raw.isCompleted, completedAtUtc: raw.completedAtUtc ?? null,
    myDay: !!raw.myDay, position: Number(raw.position ?? 0),
    createdAtUtc: raw.createdAtUtc ?? new Date().toISOString(),
    updatedAtUtc: raw.updatedAtUtc ?? new Date().toISOString(), deletedAtUtc: raw.deletedAtUtc ?? null,
  };
}
function normalizeList(raw: any): TaskList {
  return {
    id: raw.id, userId: raw.userId ?? '', name: raw.name ?? '', isDefault: !!raw.isDefault,
    createdAtUtc: raw.createdAtUtc ?? new Date().toISOString(),
    updatedAtUtc: raw.updatedAtUtc ?? new Date().toISOString(), deletedAtUtc: raw.deletedAtUtc ?? null,
  };
}
function normalizeSubtask(raw: any): Subtask {
  return {
    id: raw.id, userId: raw.userId ?? '', taskId: raw.taskId ?? '', title: raw.title ?? '', isCompleted: !!raw.isCompleted,
    position: Number(raw.position ?? 0),
    createdAtUtc: raw.createdAtUtc ?? new Date().toISOString(), updatedAtUtc: raw.updatedAtUtc ?? new Date().toISOString(), deletedAtUtc: raw.deletedAtUtc ?? null,
  };
}

/** Lists are shown alphabetically by name everywhere in the UI. */
export function compareLists(a: TaskList, b: TaskList): number {
  return a.name.localeCompare(b.name);
}

export class TaskService {
  readonly lists = signal<TaskList[]>([]);
  readonly tasks = signal<TaskItem[]>([]);
  readonly subtasks = signal<Subtask[]>([]);
  readonly error = signal<string | null>(null);
  readonly loading = signal(false);
  private activeUserId: string | null = null;
  private refreshInFlight: Promise<void> | null = null;
  private refreshInFlightStartedAt = 0;
  private lastSuccessfulSyncAtIso: string | null = null;
  private latestRefreshToken = 0;
  private readonly syncOverlapMs = 2000;

  constructor(private readonly api: ApiClient) {}

  get userId(): string | null { return this.activeUserId; }
  setActiveUser(userId: string): void { this.activeUserId = userId; }

  async load(userId: string): Promise<void> {
    this.activeUserId = userId;
    this.lastSuccessfulSyncAtIso = null;
    await this.refresh();
  }

  /**
   * Refreshes data from the server.
   * - Full refresh: loads complete lists/tasks/subtasks.
   * - Delta refresh: loads only records changed since the last successful refresh.
   * When a previous successful sync exists, refresh defaults to delta to avoid unnecessary reloads.
   * Overlapping refreshes are coalesced. Failed refreshes preserve current UI state.
   */
  async refresh(options?: TaskServiceSyncOptions): Promise<void> {
    this.requireUserId();
    // Coalesce overlapping refreshes, but don't let a stuck request block future sync forever.
    if (this.refreshInFlight && Date.now() - this.refreshInFlightStartedAt < 15000) {
      return this.refreshInFlight;
    }

    const run = this.performRefresh(options);
    this.refreshInFlightStartedAt = Date.now();
    const tracked = run.finally(() => {
      if (this.refreshInFlight === tracked) this.refreshInFlight = null;
    });
    this.refreshInFlight = tracked;
    return tracked;
  }

  private async performRefresh(options?: TaskServiceSyncOptions): Promise<void> {
    const delta = options?.delta ?? !!this.lastSuccessfulSyncAtIso;
    const useDelta = delta && !!this.lastSuccessfulSyncAtIso;
    const requestMs = options?.requestedAtMs ?? Date.now();
    const requestToken = ++this.latestRefreshToken;
    const requestedAtIso = new Date(requestMs).toISOString();

    if (!useDelta) this.loading.set(true);
    this.error.set(null);
    try {
      const changedSinceUtc = useDelta ? this.lastSuccessfulSyncAtIso! : undefined;
      const [lists, tasks, subtasks] = await Promise.all([
        this.api.getLists(changedSinceUtc ? { changedSinceUtc } : undefined),
        this.api.getTasks(changedSinceUtc ? { changedSinceUtc } : undefined),
        this.api.getSubtasks(changedSinceUtc ? { changedSinceUtc } : undefined),
      ]);

      // Ignore stale responses when a newer refresh was started.
      if (requestToken !== this.latestRefreshToken) return;

      const listPayload = (lists as any[]).map(normalizeList);
      const taskPayload = (tasks as any[]).map(normalizeTask);
      const subtaskPayload = (subtasks as any[]).map(normalizeSubtask);

      if (useDelta) {
        this.mergeLists(listPayload);
        this.mergeTasks(taskPayload);
        this.mergeSubtasks(subtaskPayload);
      } else {
        // Full refresh is authoritative for the complete snapshot (non-deleted records only).
        this.lists.set(listPayload.filter(l => !l.deletedAtUtc).sort(compareLists));
        this.tasks.set(taskPayload.filter(t => !t.deletedAtUtc));
        const taskIds = new Set(this.tasks().map(t => t.id));
        this.subtasks.set(subtaskPayload.filter(s => !s.deletedAtUtc && taskIds.has(s.taskId)));
      }

      // A small overlap avoids missing changes when server/client clocks or write timing differ slightly.
      this.lastSuccessfulSyncAtIso = new Date(requestMs - this.syncOverlapMs).toISOString();
      void requestedAtIso;
    } catch (err) {
      this.error.set(this.message(err));
      throw err;
    } finally {
      if (!useDelta) this.loading.set(false);
    }
  }

  async createList(name: string): Promise<TaskList> {
    const list = normalizeList(await this.api.createList({ name: name.trim() }));
    this.upsertList(list);
    return list;
  }
  async renameList(id: string, name: string): Promise<TaskList> {
    const list = normalizeList(await this.api.updateList(id, { name: name.trim() }));
    this.upsertList(list);
    return list;
  }
  async deleteList(id: string): Promise<void> {
    await this.api.deleteList(id);
    // Full refresh keeps list/task consistency after server-side default/list side effects.
    await this.refresh({ delta: false });
  }
  async setDefaultList(id: string): Promise<void> {
    const list = this.requireList(id);
    await this.api.updateList(id, { name: list.name, isDefault: true });
    await this.refresh({ delta: false });
  }

  async createTask(input: CreateTaskInput): Promise<TaskItem> {
    this.requireUserId();
    const task = normalizeTask(await this.api.createTask({
      listId: input.listId, title: input.title.trim(), notes: input.notes ?? '',
      dueAtUtc: input.dueAtUtc ?? null, reminderAtUtc: input.reminderAtUtc ?? null,
      isImportant: input.isImportant ?? false, isCompleted: false, completedAtUtc: null,
      myDay: input.myDay ?? false, position: input.position ?? this.nextTaskPosition(input.listId),
    
    }));
    this.markLocalMutation();
    this.upsertTask(task);
    return task;
  }

  /** Explicit "Save" operation: sends one PUT /api/tasks/{id} and applies the server response. */
  async saveTask(id: string, patch: Parameters<TaskService['updateTask']>[1]): Promise<TaskItem> {
    return this.updateTask(id, patch);
  }

  async updateTask(id: string, patch: Partial<Pick<TaskItem, 'title' | 'notes' | 'dueAtUtc' | 'reminderAtUtc' | 'isImportant' | 'myDay' | 'position'  | 'listId' | 'isCompleted' | 'completedAtUtc'>>): Promise<TaskItem> {
    const current = this.requireTask(id);
    const merged = { ...current, ...patch, title: (patch.title !== undefined ? patch.title : current.title).trim() };
    const task = normalizeTask(await this.api.updateTask(id, {
      listId: merged.listId, title: merged.title, notes: merged.notes ?? '',
      dueAtUtc: merged.dueAtUtc ?? null, reminderAtUtc: merged.reminderAtUtc ?? null,
      isImportant: !!merged.isImportant, isCompleted: !!merged.isCompleted, completedAtUtc: merged.completedAtUtc ?? null,
      myDay: !!merged.myDay, position: merged.position ?? 0,
    }));
    this.markLocalMutation();
    this.upsertTask(task);
    return task;
  }

  async setCompleted(id: string, completed: boolean): Promise<TaskItem> {
    const normalized = normalizeTask(completed ? await this.api.completeTask(id) : await this.api.reopenTask(id));
    this.markLocalMutation();
    this.upsertTask(normalized);
    return normalized;
  }
  async deleteTask(id: string): Promise<void> {
    await this.api.deleteTask(id);
    this.markLocalMutation();
    this.tasks.update(items => items.filter(i => i.id !== id));
    this.subtasks.update(items => items.filter(s => s.taskId !== id));
  }
  async moveTask(id: string, listId: string): Promise<TaskItem> {
    const task = normalizeTask(await this.api.moveTask(id, listId));
    this.markLocalMutation();
    this.upsertTask(task);
    return task;
  }
  async toggleMyDay(id: string): Promise<TaskItem> {
    const task = this.requireTask(id);
    return this.updateTask(id, { myDay: !task.myDay });
  }
  async reorderTasks(orderedIds: string[]): Promise<void> {
    for (let i = 0; i < orderedIds.length; i++) {
      const id = orderedIds[i];
      const task = this.tasks().find(t => t.id === id);
      if (!task || task.position === i) continue;
      const updated = normalizeTask(await this.api.updateTask(id, {
        listId: task.listId, title: task.title, notes: task.notes ?? '', dueAtUtc: task.dueAtUtc ?? null,
        reminderAtUtc: task.reminderAtUtc ?? null, isImportant: !!task.isImportant, isCompleted: !!task.isCompleted,
        completedAtUtc: task.completedAtUtc ?? null, myDay: !!task.myDay, position: i,
      }));
      this.markLocalMutation();
      this.upsertTask(updated);
    }
  }

  async addSubtask(taskId: string, title: string): Promise<Subtask> {
    const created = normalizeSubtask(await this.api.addStep(taskId, { title: title.trim() }));
    this.markLocalMutation();
    this.upsertSubtask(created);
    return created;
  }
  async updateSubtask(id: string, patch: Partial<Pick<Subtask, 'title' | 'isCompleted' | 'position'>>): Promise<Subtask> {
    const current = this.subtasks().find(s => s.id === id);
    if (!current) throw new Error('Subtask not found');
    const next = { ...current, ...patch, title: (patch.title !== undefined ? patch.title : current.title).trim() };
    const updated = normalizeSubtask(await this.api.updateStep(next.taskId, id, { title: next.title, isCompleted: !!next.isCompleted, position: next.position ?? 0 }));
    this.markLocalMutation();
    this.upsertSubtask(updated);
    return updated;
  }
  async deleteSubtask(id: string): Promise<void> {
    const current = this.subtasks().find(s => s.id === id);
    if (!current) return;
    await this.api.deleteStep(current.taskId, id);
    this.markLocalMutation();
    this.subtasks.update(items => items.filter(s => s.id !== id));
  }

  private markLocalMutation(): void {
    // Local mutation timestamp is tracked implicitly by server-confirmed UpdatedAtUtc on returned records.
    // This hook remains as a single place if future sync logic needs mutation fencing.
  }

  private upsertList(list: TaskList): void {
    this.mergeLists([list]);
  }
  private upsertTask(task: TaskItem): void {
    this.mergeTasks([task]);
  }
  private upsertSubtask(subtask: Subtask): void {
    this.mergeSubtasks([subtask]);
  }

  private mergeLists(incoming: TaskList[]): void {
    const merged = this.mergeById(this.lists(), incoming).filter(l => !l.deletedAtUtc).sort(compareLists);
    this.lists.set(merged);
  }

  private mergeTasks(incoming: TaskItem[]): void {
    const merged = this.mergeById(this.tasks(), incoming).filter(t => !t.deletedAtUtc);
    this.tasks.set(merged);
    const taskIds = new Set(merged.map(t => t.id));
    // Keep subtasks consistent when tasks disappear due to delete/move visibility rules.
    this.subtasks.update(items => items.filter(s => taskIds.has(s.taskId) && !s.deletedAtUtc));
  }

  private mergeSubtasks(incoming: Subtask[]): void {
    const taskIds = new Set(this.tasks().map(t => t.id));
    const merged = this.mergeById(this.subtasks(), incoming)
      .filter(s => !s.deletedAtUtc && taskIds.has(s.taskId));
    this.subtasks.set(merged);
  }

  /**
   * Timestamp-based merge: newer updatedAtUtc wins; repeated records are safe.
   * This also prevents older refresh payloads from rolling back newer local server-confirmed state.
   */
  private mergeById<T extends { id: string; updatedAtUtc: string; deletedAtUtc: string | null }>(current: T[], incoming: T[]): T[] {
    if (incoming.length === 0) return current;
    const map = new Map(current.map(item => [item.id, item]));
    for (const item of incoming) {
      const existing = map.get(item.id);
      if (!existing || this.isNewerOrSame(item.updatedAtUtc, existing.updatedAtUtc)) {
        map.set(item.id, item);
      }
    }
    return Array.from(map.values());
  }

  private isNewerOrSame(incomingIso: string, existingIso: string): boolean {
    const incoming = Date.parse(incomingIso);
    const existing = Date.parse(existingIso);
    if (Number.isNaN(incoming) || Number.isNaN(existing)) return true;
    return incoming >= existing;
  }

  private requireUserId(): string { if (!this.activeUserId) throw new Error('No active user loaded'); return this.activeUserId; }
  private requireList(id: string): TaskList { const v = this.lists().find(l => l.id === id); if (!v) throw new Error('List not found'); return v; }
  private requireTask(id: string): TaskItem { const v = this.tasks().find(t => t.id === id); if (!v) throw new Error('Task not found'); return v; }
  private nextTaskPosition(listId: string): number {
    const tasks = this.tasks().filter(t => t.listId === listId && !t.deletedAtUtc);
    return tasks.length === 0 ? 0 : Math.max(...tasks.map(t => t.position)) + 1;
  }
  private message(err: unknown): string {
    if (err instanceof ApiError) return err.message;
    if (err instanceof Error) return err.message;
    return 'Request failed.';
  }
}

