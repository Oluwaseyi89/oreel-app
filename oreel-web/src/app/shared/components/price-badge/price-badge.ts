import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { MoneyPipe } from '../../pipes/money.pipe';

@Component({
  selector: 'app-price-badge',
  imports: [MoneyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (from()) {
      <span class="from">From</span>
    }
    <span class="now" [class.on-sale]="onSale()">{{ priceCents() | money }}</span>
    @if (onSale()) {
      <s class="was">{{ compareAtCents() | money }}</s>
      <span class="off">-{{ percentOff() }}%</span>
    }
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: baseline;
      flex-wrap: wrap;
      gap: 6px;
      font-variant-numeric: tabular-nums;
    }
    .from {
      font-size: 0.8em;
      color: var(--text-muted);
    }
    .now {
      font-weight: 700;
    }
    .now.on-sale {
      color: var(--brand-text);
    }
    .was {
      color: var(--text-subtle);
      font-size: 0.85em;
    }
    .off {
      font-size: 0.72em;
      font-weight: 800;
      color: var(--brand-text);
    }
  `,
})
export class PriceBadge {
  readonly priceCents = input.required<number>();
  readonly compareAtCents = input<number | undefined>(undefined);
  /** Prefix "From" when sizes are priced differently. */
  readonly from = input(false);

  protected readonly onSale = computed(() => (this.compareAtCents() ?? 0) > this.priceCents());
  protected readonly percentOff = computed(() =>
    Math.round((1 - this.priceCents() / (this.compareAtCents() ?? this.priceCents())) * 100),
  );
}
