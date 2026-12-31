import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { of } from 'rxjs';
import { TestBed } from '@angular/core/testing';
import { TaskList } from './task-list';
import { AppState } from './core/app-state';
import { EditorService } from './core/editor-service';
import { TaskService } from './core/task-service';
import type { TaskItem, TaskList as TaskListModel } from './core/models';

const blogId = '11111111-1111-4111-8111-111111111103';

function makeList(id: string, name: string): TaskListModel {
  return {
    id, userId: 'u1', name, isDefault: false,
    createdAtUtc: '2026-01-01T00:00:00Z', updatedAtUtc: '2026-01-01T00:00:00Z', deletedAtUtc: null,
  };
}

function makeTask(id: string, listId: string, title: string): TaskItem {
  return {
    id, userId: 'u1', listId, title, notes: '',
    dueAtUtc: null, reminderAtUtc: null, isImportant: false,
    isCompleted: false, completedAtUtc: null, myDay: false, position: 0,
    createdAtUtc: '2026-01-01T00:00:00Z', updatedAtUtc: '2026-01-01T00:00:00Z', deletedAtUtc: null,
  };
}

function setup(params: ReturnType<typeof convertToParamMap>): TaskList {
  const task = new TaskService({} as never);
  task.lists.set([makeList(blogId, 'Blog'), makeList('l2', 'Home')]);
  task.tasks.set([makeTask('t1', blogId, 'Blog post'), makeTask('t2', 'l2', 'Groceries')]);

  TestBed.configureTestingModule({
    providers: [
      TaskList,
      AppState,
      EditorService,
      { provide: TaskService, useValue: task },
      { provide: ActivatedRoute, useValue: { paramMap: of(params), snapshot: { paramMap: params } } },
    ],
  });
  return TestBed.inject(TaskList);
}

describe('TaskList route slug', () => {
  it('resolves a list slug to the matching list and filters its tasks', () => {
    const component = setup(convertToParamMap({ slug: 'blog' }));

    expect(component['headerTitle']()).toBe('Blog');
    expect(component['filteredTasks']().map(t => t.title)).toEqual(['Blog post']);
  });

  it('falls back to all tasks for an unknown slug', () => {
    const component = setup(convertToParamMap({ slug: 'missing' }));

    expect(component['headerTitle']()).toBe('All Tasks');
    expect(component['filteredTasks']().map(t => t.title)).toEqual(['Blog post', 'Groceries']);
  });
});

describe('TaskList delete confirmation', () => {
  beforeEach(() => {
    setup(convertToParamMap({ slug: 'blog' }));
  });

  function clickDelete(): ReturnType<typeof vi.fn> {
    const deleteTask = vi.spyOn(TestBed.inject(TaskService), 'deleteTask').mockResolvedValue();
    const fixture = TestBed.createComponent(TaskList);
    fixture.detectChanges();
    const button = fixture.nativeElement.querySelector('[data-testid="task-delete"]') as HTMLButtonElement;
    button.click();
    return deleteTask;
  }

  it('asks for confirmation and deletes the task when confirmed', async () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(true);

    const deleteTask = clickDelete();
    await Promise.resolve();

    expect(confirmSpy).toHaveBeenCalledWith('Delete this task?');
    expect(deleteTask).toHaveBeenCalledWith('t1');
    confirmSpy.mockRestore();
  });

  it('does not delete the task when confirmation is declined', () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(false);

    const deleteTask = clickDelete();

    expect(confirmSpy).toHaveBeenCalledWith('Delete this task?');
    expect(deleteTask).not.toHaveBeenCalled();
    confirmSpy.mockRestore();
  });
});
