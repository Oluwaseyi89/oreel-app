import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { CatalogService } from '../../core/services/catalog.service';
import { SavedStore } from '../../state/picks/saved.store';
import { Icon } from '../../shared/components/icon/icon';
import { ProductCard } from '../../shared/components/product-card/product-card';

@Component({
  selector: 'app-wishlist',
  imports: [RouterLink, Icon, ProductCard],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="container head">
      <p class="eyebrow">Wishlist</p>
      <h1 class="display">Saved for later</h1>
    </section>
    <section class="container section">
      @if (!auth.isSignedIn()) {
        <div class="empty">
          <span class="empty-icon"><app-icon name="heart" [size]="30" /></span>
          <p class="muted">Sign in to keep a wishlist that follows you to every device.</p>
          <a routerLink="/sign-in" [queryParams]="{ returnUrl: '/wishlist' }" class="btn btn-primary">Sign in</a>
        </div>
      } @else if (products().length) {
        <div class="product-grid">
          @for (p of products(); track p.id) {
            <app-product-card [product]="p" />
          }
        </div>
      } @else {
        <div class="empty">
          <span class="empty-icon"><app-icon name="heart" [size]="30" /></span>
          <p class="muted">Tap the heart on anything you love and it'll live here.</p>
          <a routerLink="/shop" class="btn btn-primary">Find something you love</a>
        </div>
      }
    </section>
  `,
  styles: `
    .head {
      padding-block: var(--space-5) 0;

      h1 {
        margin-top: var(--space-1);
        font-size: clamp(2.2rem, 9vw, 3.6rem);
      }
    }
    .empty {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: var(--space-3);
      padding-block: var(--space-6);
      text-align: center;
    }
    .empty-icon {
      display: grid;
      place-items: center;
      width: 84px;
      height: 84px;
      border-radius: 50%;
      background: var(--brand-soft);
      color: var(--brand);
    }
  `,
})
export class Wishlist {
  private readonly catalog = inject(CatalogService);
  private readonly saved = inject(SavedStore);
  protected readonly auth = inject(AuthService);

  protected readonly products = computed(() => this.catalog.productsFor(this.saved.productIds()));
}
