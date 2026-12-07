import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PickRepository } from '../../core/data/repositories';
import { CatalogService } from '../../core/services/catalog.service';
import { Icon } from '../../shared/components/icon/icon';
import { ProductArt } from '../../shared/components/product-art/product-art';
import { ProductCard } from '../../shared/components/product-card/product-card';
import { PickCard } from '../picks/pick-card/pick-card';

@Component({
  selector: 'app-home',
  imports: [RouterLink, Icon, ProductArt, ProductCard, PickCard],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './home.html',
  styleUrl: './home.scss',
})
export class Home {
  private readonly catalog = inject(CatalogService);
  private readonly picks = inject(PickRepository);

  protected readonly categories = this.catalog.categories();
  protected readonly newIn = this.catalog.newArrivals();
  protected readonly heroProducts = this.catalog.productsFor(['satin-slip-dress', 'sculpted-top-handle', 'pointed-slingback']);
  protected readonly editProducts = this.catalog.productsFor(['wool-wrap-coat', 'leather-mini-skirt', 'mary-jane-flat']);
  protected readonly trendingPicks = computed(() => [...this.picks.all()].sort((a, b) => b.saves - a.saves).slice(0, 4));

  protected readonly announcements = [
    'Free express shipping over $500',
    'Pay by card or crypto',
    'New drops five days a week',
    'Free returns within 30 days',
  ];

  protected readonly promises = [
    { icon: 'shield' as const, title: 'Authenticity guaranteed', body: 'Every piece is verified before it ships.' },
    { icon: 'coin' as const, title: 'Card or crypto', body: 'Checkout in your currency, or settle in crypto.' },
    { icon: 'truck' as const, title: 'Express delivery', body: 'Tracked, insured and free over $500.' },
  ];
}
