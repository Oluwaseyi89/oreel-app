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

  protected readonly departments = this.catalog.departments();
  protected readonly categories = this.catalog.categories();
  protected readonly newIn = this.catalog.newArrivals();
  protected readonly beautyCounter = [
    ...this.catalog.search({ department: 'beauty' }),
    ...this.catalog.search({ department: 'fragrance' }),
  ];
  protected readonly heroProducts = this.catalog.productsFor(['satin-slip-dress', 'oud-rose-parfum', 'velvet-matte-lipstick']);
  protected readonly editProducts = this.catalog.productsFor(['wool-wrap-coat', 'cocoa-vanilla-extrait', 'mary-jane-flat']);
  protected readonly trendingPicks = computed(() => [...this.picks.all()].sort((a, b) => b.saves - a.saves).slice(0, 4));

  protected readonly announcements = [
    'Free express shipping over $500',
    'Pay by card or crypto',
    'Beauty & fragrance sealed and verified',
    'New drops five days a week',
    'Easy returns on fashion & sealed beauty',
  ];

  protected readonly promises = [
    { icon: 'shield' as const, title: 'Authenticity guaranteed', body: 'Every piece, wig and sealed bottle is verified before it ships.' },
    { icon: 'coin' as const, title: 'Card or crypto', body: 'Checkout in your currency, or settle in crypto.' },
    { icon: 'truck' as const, title: 'Express delivery', body: 'Tracked, insured and free over $500.' },
  ];
}
