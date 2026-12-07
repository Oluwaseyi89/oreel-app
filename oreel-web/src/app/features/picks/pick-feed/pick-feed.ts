import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { PickRepository } from '../../../core/data/repositories';
import { PickCard } from '../pick-card/pick-card';

/** Discover: masonry feed of community Picks, filterable by mood. */
@Component({
  selector: 'app-pick-feed',
  imports: [PickCard],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="container head">
      <p class="eyebrow">Discover</p>
      <h1 class="display">Picks, curated<br />by people with <em>taste</em>.</h1>
      <div class="chips" role="tablist" aria-label="Filter by mood">
        @for (m of moods(); track m) {
          <button
            type="button"
            role="tab"
            class="chip"
            [class.is-active]="mood() === m"
            [attr.aria-selected]="mood() === m"
            (click)="mood.set(m)"
          >
            {{ m }}
          </button>
        }
      </div>
    </section>

    <section class="container">
      <div class="masonry">
        @for (p of visible(); track p.id; let i = $index) {
          <app-pick-card [pick]="p" class="rise" [style.animation-delay.ms]="i * 60" />
        } @empty {
          <p class="muted">No picks in this mood yet.</p>
        }
      </div>
    </section>
  `,
  styles: `
    @use 'styles/breakpoints' as bp;

    .head {
      padding-block: var(--space-6) var(--space-4);

      h1 {
        margin-block: var(--space-2) var(--space-5);
        font-size: clamp(2.2rem, 9vw, 4rem);
      }

      em {
        color: var(--brand-text);
      }
    }

    .chips {
      margin-inline: calc(var(--space-4) * -1);
      padding-inline: var(--space-4);
    }

    .masonry {
      columns: 2;
      column-gap: var(--space-3);

      app-pick-card {
        margin-bottom: var(--space-3);
      }

      @include bp.tablet-up {
        columns: 3;
      }

      @include bp.desktop-up {
        columns: 4;
        column-gap: var(--space-4);
      }
    }
  `,
})
export class PickFeed {
  private readonly picks = inject(PickRepository);

  protected readonly mood = signal('All');
  protected readonly moods = computed(() => ['All', ...new Set(this.picks.all().map((p) => p.mood))]);
  protected readonly visible = computed(() => {
    const m = this.mood();
    return this.picks.all().filter((p) => m === 'All' || p.mood === m);
  });
}
