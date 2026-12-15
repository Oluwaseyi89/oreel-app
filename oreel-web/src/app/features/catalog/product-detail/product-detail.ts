import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { Location } from '@angular/common';
import { RouterLink } from '@angular/router';
import { apiErrorMessage } from '../../../core/api/api-error';
import { compareAtCentsFor, findVariant, fromPriceCents, hasVariablePrice, unitPriceCents } from '../../../core/models/pricing';
import { CatalogService } from '../../../core/services/catalog.service';
import { ToastService } from '../../../core/services/toast.service';
import { CartStore } from '../../../state/cart/cart.store';
import { SaveActions } from '../../../state/picks/save-actions';
import { SavedStore } from '../../../state/picks/saved.store';
import { Icon } from '../../../shared/components/icon/icon';
import { ProductArt } from '../../../shared/components/product-art/product-art';
import { ProductCard } from '../../../shared/components/product-card/product-card';
import { StickyAddToCart } from '../../../shared/components/sticky-add-to-cart/sticky-add-to-cart';

/** Gallery views: the same piece shot at slightly different angles. */
const GALLERY_ANGLES = [0, -8, 8];

@Component({
  selector: 'app-product-detail',
  imports: [RouterLink, Icon, ProductArt, ProductCard, StickyAddToCart],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './product-detail.html',
  styleUrl: './product-detail.scss',
})
export class ProductDetail {
  private readonly catalog = inject(CatalogService);
  private readonly cart = inject(CartStore);
  private readonly saved = inject(SavedStore);
  private readonly saves = inject(SaveActions);
  private readonly toast = inject(ToastService);
  private readonly location = inject(Location);

  /** Bound from the :id route param. */
  readonly id = input.required<string>();

  protected readonly product = computed(() => this.catalog.product(this.id()));
  /** Department vocabulary: "Shade" vs "Colour", "Volume" vs "Size", returns policy. */
  protected readonly dept = computed(() => {
    const p = this.product();
    return p ? this.catalog.departmentOf(p) : undefined;
  });
  protected readonly related = computed(() => {
    const p = this.product();
    return p ? this.catalog.related(p) : [];
  });

  // Selections reset whenever the product changes.
  protected readonly colorIndex = linkedSignal({ source: this.id, computation: () => 0 });
  protected readonly size = linkedSignal<string, string | null>({
    source: this.id,
    computation: () => {
      const sizes = this.product()?.sizes ?? [];
      return sizes.length === 1 ? sizes[0] : null;
    },
  });
  protected readonly slide = signal(0);
  protected readonly openDetail = signal<string | null>('details');

  protected readonly angles = GALLERY_ANGLES;
  protected readonly color = computed(() => this.product()?.colors[this.colorIndex()]);
  protected readonly isSaved = computed(() => this.saved.productIds().includes(this.id()));
  protected readonly adding = signal(false);
  /** The exact variant chosen, once a size is picked. */
  protected readonly variant = computed(() => {
    const p = this.product();
    const size = this.size();
    return p && size ? findVariant(p, this.colorIndex(), size) : undefined;
  });
  protected readonly soldOut = computed(() => !!this.size() && this.variant()?.inStock === false);
  protected readonly ctaLabel = computed(() => {
    if (!this.size()) return `Select ${(this.dept()?.sizeLabel ?? 'size').toLowerCase()}`;
    if (this.soldOut()) return 'Sold out';
    return this.adding() ? 'Adding…' : 'Add to bag';
  });
  /** Single-option products (one shade, one volume) skip the picker. */
  protected readonly showSizes = computed(() => (this.product()?.sizes.length ?? 0) > 1);
  protected readonly showColors = computed(() => (this.product()?.colors.length ?? 0) > 1);
  protected readonly price = computed(() => {
    const p = this.product();
    if (!p) return 0;
    const size = this.size();
    return size ? unitPriceCents(p, size) : fromPriceCents(p);
  });
  protected readonly compareAt = computed(() => {
    const p = this.product();
    return p ? compareAtCentsFor(p, this.size()) : undefined;
  });
  protected readonly priceIsFrom = computed(() => {
    const p = this.product();
    return !!p && !this.size() && hasVariablePrice(p);
  });

  protected back(): void {
    this.location.back();
  }

  protected onGalleryScroll(el: HTMLElement): void {
    this.slide.set(Math.round(el.scrollLeft / el.clientWidth));
  }

  protected toggleSave(): void {
    void this.saves.toggleProduct(this.id());
  }

  protected toggleSection(key: string): void {
    this.openDetail.update((k) => (k === key ? null : key));
  }

  protected async addToBag(): Promise<void> {
    const size = this.size();
    if (!size) {
      this.toast.show(`Choose your ${(this.dept()?.sizeLabel ?? 'size').toLowerCase()} first`);
      return;
    }
    if (this.soldOut()) {
      this.toast.show('That option is sold out');
      return;
    }
    if (this.adding()) return;

    this.adding.set(true);
    try {
      await this.cart.add({ productId: this.id(), colorIndex: this.colorIndex(), size });
      this.toast.show('Added to your bag');
    } catch (error) {
      this.toast.show(apiErrorMessage(error, 'That option is not available.'));
    } finally {
      this.adding.set(false);
    }
  }
}
