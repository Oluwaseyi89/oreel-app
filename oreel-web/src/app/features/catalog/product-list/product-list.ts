import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { CategorySlug } from '../../../core/models/catalog.models';
import { CatalogService, SORT_STRATEGIES, SortKey, isSortKey } from '../../../core/services/catalog.service';
import { Icon } from '../../../shared/components/icon/icon';
import { ProductCard } from '../../../shared/components/product-card/product-card';

/**
 * Shop: search, category filter and sort. All state lives in the URL query
 * params so any filtered view is linkable (Plan.md §7.4 search-and-filters).
 */
@Component({
  selector: 'app-product-list',
  imports: [Icon, ProductCard],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './product-list.html',
  styleUrl: './product-list.scss',
})
export class ProductList {
  private readonly catalog = inject(CatalogService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly categories = this.catalog.categories();
  protected readonly sortOptions = Object.entries(SORT_STRATEGIES).map(([key, s]) => ({ key: key as SortKey, label: s.label }));

  private readonly params = toSignal(this.route.queryParamMap, {
    initialValue: this.route.snapshot.queryParamMap,
  });

  protected readonly q = computed(() => this.params().get('q') ?? '');
  protected readonly category = computed(() => {
    const c = this.params().get('category');
    return this.categories.some((x) => x.slug === c) ? (c as CategorySlug) : null;
  });
  protected readonly sort = computed<SortKey>(() => {
    const s = this.params().get('sort');
    return isSortKey(s) ? s : 'recommended';
  });

  protected readonly results = computed(() =>
    this.catalog.search({ q: this.q(), category: this.category(), sort: this.sort() }),
  );

  protected readonly heading = computed(
    () => this.categories.find((c) => c.slug === this.category())?.label ?? (this.sort() === 'newest' ? 'New in' : 'Shop all'),
  );

  protected setQuery(q: string): void {
    this.update({ q: q || null });
  }

  protected setCategory(category: CategorySlug | null): void {
    this.update({ category });
  }

  protected setSort(sort: string): void {
    this.update({ sort: sort === 'recommended' ? null : sort });
  }

  protected clear(): void {
    this.router.navigate([], { relativeTo: this.route, queryParams: {} });
  }

  private update(queryParams: Record<string, string | null>): void {
    this.router.navigate([], { relativeTo: this.route, queryParams, queryParamsHandling: 'merge', replaceUrl: true });
  }
}
