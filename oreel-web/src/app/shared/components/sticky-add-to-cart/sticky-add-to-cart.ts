import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Icon } from '../icon/icon';
import { PriceBadge } from '../price-badge/price-badge';

/**
 * Presentational sticky purchase bar for full-screen product pages on mobile.
 * Knows nothing about the cart — it reports intent through (add).
 */
@Component({
  selector: 'app-sticky-add-to-cart',
  imports: [Icon, PriceBadge],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="bar">
      <div class="price">
        <span class="hint">{{ hint() }}</span>
        <app-price-badge [priceCents]="priceCents()" [compareAtCents]="compareAtCents()" [from]="from()" />
      </div>
      <button type="button" class="btn btn-primary" [disabled]="disabled()" (click)="add.emit()">
        <app-icon name="bag" [size]="18" />
        {{ label() }}
      </button>
    </div>
  `,
  styles: `
    @use 'styles/breakpoints' as bp;

    :host {
      position: fixed;
      z-index: 40;
      left: 0;
      right: 0;
      bottom: 0;
      padding: var(--space-3) var(--space-4) calc(var(--space-3) + env(safe-area-inset-bottom));
      background: var(--glass);
      backdrop-filter: saturate(1.6) blur(18px);
      -webkit-backdrop-filter: saturate(1.6) blur(18px);
      border-top: 1px solid var(--hairline);
      animation: slide-up 0.4s var(--ease-out) both;
    }
    .bar {
      display: flex;
      align-items: center;
      gap: var(--space-4);
      max-width: 640px;
      margin-inline: auto;
    }
    .price {
      display: flex;
      flex-direction: column;
      font-size: 1.1rem;
    }
    .hint {
      font-size: 0.72rem;
      line-height: 1.3;
      color: var(--text-muted);
    }
    .btn {
      flex: none;
      min-width: 44%;
      white-space: nowrap;
      padding-inline: var(--space-4);
    }
    .price {
      flex: 1;
      min-width: 0;
    }
    @keyframes slide-up {
      from {
        transform: translateY(100%);
      }
    }
    @include bp.desktop-up {
      :host {
        position: static;
        padding: 0;
        background: none;
        backdrop-filter: none;
        -webkit-backdrop-filter: none;
        border: 0;
        animation: none;
      }
      .bar {
        max-width: none;
      }
    }
  `,
})
export class StickyAddToCart {
  readonly priceCents = input.required<number>();
  readonly compareAtCents = input<number | undefined>(undefined);
  readonly from = input(false);
  readonly label = input('Add to bag');
  readonly hint = input('');
  readonly disabled = input(false);
  readonly add = output<void>();
}
