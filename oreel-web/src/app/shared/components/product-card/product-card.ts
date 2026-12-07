import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Product } from '../../../core/models/catalog.models';
import { fromPriceCents, hasVariablePrice } from '../../../core/models/pricing';
import { ToastService } from '../../../core/services/toast.service';
import { SavedStore } from '../../../state/picks/saved.store';
import { Icon } from '../icon/icon';
import { PriceBadge } from '../price-badge/price-badge';
import { ProductArt } from '../product-art/product-art';

@Component({
  selector: 'app-product-card',
  imports: [RouterLink, Icon, PriceBadge, ProductArt],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './product-card.html',
  styleUrl: './product-card.scss',
})
export class ProductCard {
  private readonly saved = inject(SavedStore);
  private readonly toast = inject(ToastService);

  readonly product = input.required<Product>();
  /** Taller editorial crop for hero rails. */
  readonly tall = input(false);

  protected readonly fromPrice = computed(() => fromPriceCents(this.product()));
  protected readonly variablePrice = computed(() => hasVariablePrice(this.product()));
  protected readonly isSaved = computed(() => this.saved.productIds().includes(this.product().id));

  protected toggleSave(event: Event): void {
    event.preventDefault();
    event.stopPropagation();
    const nowSaved = this.saved.toggleProduct(this.product().id);
    this.toast.show(nowSaved ? 'Saved to your wishlist' : 'Removed from wishlist');
  }
}
