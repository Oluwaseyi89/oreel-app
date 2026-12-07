import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { PickRepository } from '../../../core/data/repositories';
import { CatalogService } from '../../../core/services/catalog.service';
import { ToastService } from '../../../core/services/toast.service';
import { SavedStore } from '../../../state/picks/saved.store';
import { Icon } from '../../../shared/components/icon/icon';
import { ProductCard } from '../../../shared/components/product-card/product-card';
import { InitialsPipe } from '../../../shared/pipes/initials.pipe';

@Component({
  selector: 'app-pick-detail',
  imports: [RouterLink, DecimalPipe, InitialsPipe, Icon, ProductCard],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (pick(); as p) {
      <section class="container head">
        <a routerLink="/discover" class="back"><app-icon name="back" [size]="18" /> Discover</a>
        <p class="eyebrow">{{ p.mood }} · {{ products().length }} pieces</p>
        <h1 class="display">{{ p.title }}</h1>
        <div class="curator">
          <span class="avatar">{{ p.curator | initials }}</span>
          <div>
            <strong>{{ p.curator }}</strong>
            <span class="muted">&#64;{{ p.curatorHandle }}</span>
          </div>
          <button type="button" class="btn" [class.btn-primary]="!isSaved()" [class.btn-ghost]="isSaved()" (click)="toggle()">
            <app-icon name="heart" [size]="18" [filled]="isSaved()" />
            {{ isSaved() ? 'Saved' : 'Save' }} · {{ p.saves + (isSaved() ? 1 : 0) | number }}
          </button>
        </div>
      </section>
      <section class="container section">
        <div class="product-grid">
          @for (prod of products(); track prod.id) {
            <app-product-card [product]="prod" />
          }
        </div>
      </section>
    } @else {
      <section class="container head">
        <h1 class="display">Pick not found</h1>
        <a routerLink="/discover" class="btn btn-primary">Back to Discover</a>
      </section>
    }
  `,
  styles: `
    .head {
      padding-block: var(--space-5) 0;

      h1 {
        margin-block: var(--space-2) var(--space-4);
        font-size: clamp(2.2rem, 9vw, 3.8rem);
      }
    }
    .back {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      margin-bottom: var(--space-4);
      font-size: 0.85rem;
      font-weight: 600;
      color: var(--text-muted);
    }
    .curator {
      display: flex;
      align-items: center;
      gap: var(--space-3);
      flex-wrap: wrap;

      div {
        display: flex;
        flex-direction: column;
        flex: 1;
        line-height: 1.3;
        font-size: 0.9rem;
      }
    }
    .avatar {
      display: grid;
      place-items: center;
      width: 44px;
      height: 44px;
      border-radius: 50%;
      background: var(--brand-soft);
      color: var(--brand-text);
      font-weight: 800;
    }
  `,
})
export class PickDetail {
  private readonly picks = inject(PickRepository);
  private readonly catalog = inject(CatalogService);
  private readonly saved = inject(SavedStore);
  private readonly toast = inject(ToastService);

  /** Bound from the :id route param. */
  readonly id = input.required<string>();

  protected readonly pick = computed(() => this.picks.byId(this.id()));
  protected readonly products = computed(() => this.catalog.productsFor(this.pick()?.productIds ?? []));
  protected readonly isSaved = computed(() => this.saved.pickIds().includes(this.id()));

  protected toggle(): void {
    this.toast.show(this.saved.togglePick(this.id()) ? 'Pick saved' : 'Pick removed');
  }
}
