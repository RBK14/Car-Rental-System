import { Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { Icon } from '../icon/icon';

export type StepState = 'done' | 'current' | 'upcoming';

/**
 * Progress of a multi-step process ("Stepper" and "Step" in Figma): steps before `current` are done, the current one
 * has `aria-current="step"`, connectors after done steps are green.
 */
@Component({
  selector: 'app-stepper',
  imports: [Icon, TranslocoPipe],
  template: `
    <ol class="stepper" role="list" [attr.aria-label]="label()">
      @for (step of items(); track $index; let last = $last) {
        <li
          class="step"
          [class]="'step--' + step.state"
          [attr.aria-current]="step.state === 'current' ? 'step' : null"
        >
          <span class="step__indicator" aria-hidden="true">
            @if (step.state === 'done') {
              <app-icon name="check" [size]="16" />
            } @else {
              {{ step.number }}
            }
          </span>
          <span class="step__text">
            <span class="step__overline">{{
              'ui.stepper.step' | transloco: { number: step.number }
            }}</span>
            <span class="step__label">{{ step.label }}</span>
            <span class="visually-hidden">{{ 'ui.stepper.state.' + step.state | transloco }}</span>
          </span>
        </li>
        @if (!last) {
          <li
            class="stepper__connector"
            [class.stepper__connector--done]="step.state === 'done'"
            aria-hidden="true"
          ></li>
        }
      }
    </ol>
  `,
  styles: `
    .stepper {
      display: flex;
      align-items: center;
      gap: var(--space-16);
      padding: var(--space-20) var(--space-24);
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
    }

    .step {
      display: flex;
      align-items: center;
      gap: var(--space-10);
      flex-shrink: 0;
    }

    .step__indicator {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 32px;
      height: 32px;
      border-radius: var(--radius-full);
      font: var(--font-body-sm-semibold);
    }

    .step--done .step__indicator {
      background: var(--color-bg-brand);
      color: var(--color-icon-inverse);
    }

    .step--current .step__indicator {
      border: 2px solid var(--color-border-brand);
      background: var(--color-bg-surface);
      color: var(--color-text-brand);
    }

    .step--upcoming .step__indicator {
      background: var(--color-bg-subtle);
      color: var(--color-text-tertiary);
    }

    .step__text {
      display: flex;
      flex-direction: column;
    }

    .step__overline {
      font: var(--font-overline);
      letter-spacing: var(--tracking-overline);
      text-transform: uppercase;
      color: var(--color-text-tertiary);
    }

    .step__label {
      font: var(--font-body-sm-semibold);
      color: var(--color-text-primary);
    }

    .step--upcoming .step__overline {
      color: var(--color-text-disabled);
    }

    .step--upcoming .step__label {
      color: var(--color-text-tertiary);
    }

    .stepper__connector {
      flex: 1 1 auto;
      min-width: var(--space-16);
      height: 2px;
      border-radius: 1px;
      background: var(--color-bg-muted);
    }

    .stepper__connector--done {
      background: var(--color-bg-brand);
    }
  `,
})
export class Stepper {
  readonly label = input.required<string>();
  readonly steps = input.required<readonly string[]>();
  /** Index (from 0) of the current step. */
  readonly current = input(0);

  protected readonly items = computed(() =>
    this.steps().map((label, index) => ({
      label,
      number: index + 1,
      state: (index < this.current()
        ? 'done'
        : index === this.current()
          ? 'current'
          : 'upcoming') satisfies StepState,
    })),
  );
}
