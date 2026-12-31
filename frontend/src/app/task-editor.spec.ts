import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TaskEditor } from './task-editor';
import { EditorService } from './core/editor-service';
import { TaskService } from './core/task-service';
import type { Subtask, TaskItem } from './core/models';

const taskId = '11111111-1111-4111-8111-111111111103';

function makeTask(): TaskItem {
  return {
    id: taskId, userId: 'u1', listId: 'l1', title: 'Write post', notes: '',
    dueAtUtc: null, reminderAtUtc: null, isImportant: false,
    isCompleted: false, completedAtUtc: null, myDay: false, position: 0,
    createdAtUtc: '2026-01-01T00:00:00Z', updatedAtUtc: '2026-01-01T00:00:00Z', deletedAtUtc: null,
  };
}

describe('TaskEditor new step', () => {
  let editor: EditorService;
  let addSubtask: ReturnType<typeof vi.fn>;
  let deleteTask: ReturnType<typeof vi.fn>;

  beforeEach(() => {
    editor = new EditorService();
    editor.open(makeTask());
    addSubtask = vi.fn().mockResolvedValue({} as Subtask);
    deleteTask = vi.fn().mockResolvedValue(undefined);

    TestBed.configureTestingModule({
      imports: [TaskEditor],
      providers: [
        TaskEditor,
        { provide: EditorService, useValue: editor },
        { provide: TaskService, useValue: { lists: signal([]), subtasks: signal([]), addSubtask, deleteTask } },
      ],
    });
  });

  function render() {
    const fixture = TestBed.createComponent(TaskEditor);
    fixture.detectChanges();
    return {
      fixture,
      input: fixture.nativeElement.querySelector('.inline-add') as HTMLInputElement,
      plus: fixture.nativeElement.querySelector('.step-plus') as HTMLButtonElement,
      form: fixture.nativeElement.querySelector('.step-add') as HTMLFormElement,
    };
  }

  function type(fixture: ReturnType<typeof render>['fixture'], input: HTMLInputElement, value: string): void {
    input.value = value;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  it('saves the new step when the plus button is pressed', async () => {
    const { fixture, input, plus } = render();
    type(fixture, input, '  Outline  ');

    expect(plus.disabled).toBe(false);
    plus.click();
    await Promise.resolve();

    expect(addSubtask).toHaveBeenCalledTimes(1);
    expect(addSubtask).toHaveBeenCalledWith(taskId, 'Outline');
    expect(editor.newStep()).toBe('');
  });

  it('does nothing when the plus button is pressed with an empty input', () => {
    const { plus } = render();

    expect(plus.disabled).toBe(true);
    plus.click();

    expect(addSubtask).not.toHaveBeenCalled();
  });

  it('saves the new step once when the form is submitted via the keyboard', async () => {
    const { fixture, input, form } = render();
    expect(input.getAttribute('enterkeyhint')).toBe('done');
    type(fixture, input, 'Proofread');

    form.dispatchEvent(new Event('submit', { cancelable: true, bubbles: true }));
    await Promise.resolve();

    expect(addSubtask).toHaveBeenCalledTimes(1);
    expect(addSubtask).toHaveBeenCalledWith(taskId, 'Proofread');
    expect(editor.newStep()).toBe('');
  });

  it('asks for confirmation and deletes the task when confirmed', async () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(true);
    const fixture = TestBed.createComponent(TaskEditor);
    fixture.detectChanges();
    const button = fixture.nativeElement.querySelector('.editor-foot .danger') as HTMLButtonElement;

    button.click();
    await Promise.resolve();

    expect(confirmSpy).toHaveBeenCalledWith('Delete this task?');
    expect(deleteTask).toHaveBeenCalledWith(taskId);
    expect(editor.item()).toBeNull();
    confirmSpy.mockRestore();
  });

  it('keeps the task when the delete confirmation is declined', async () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const fixture = TestBed.createComponent(TaskEditor);
    fixture.detectChanges();
    const button = fixture.nativeElement.querySelector('.editor-foot .danger') as HTMLButtonElement;

    button.click();
    await Promise.resolve();

    expect(confirmSpy).toHaveBeenCalledWith('Delete this task?');
    expect(deleteTask).not.toHaveBeenCalled();
    expect(editor.item()?.id).toBe(taskId);
    confirmSpy.mockRestore();
  });
});
