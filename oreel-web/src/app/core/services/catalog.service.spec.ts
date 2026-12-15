import { TestBed } from '@angular/core/testing';
import { ProductRepository } from '../data/repositories';
import { Category, Department, Product } from '../models/catalog.models';
import { CatalogService } from './catalog.service';

const make = (id: string, over: Partial<Product> = {}): Product => ({
  id,
  name: id,
  brand: 'Test',
  category: 'dresses',
  silhouette: 'dress',
  priceCents: 1000,
  colors: [{ name: 'Rose', hex: '#f0a' }],
  sizes: ['M'],
  description: '',
  details: [],
  rating: 5,
  reviewCount: 0,
  variants: [],
  ...over,
});

/**
 * A fake repository proves CatalogService depends only on the abstraction.
 * (Implements rather than extends, so it doesn't inherit the contract's default provider.)
 */
class FakeProductRepository implements ProductRepository {
  private readonly items = [
    make('a', { priceCents: 3000, name: 'Satin slip' }),
    make('b', { priceCents: 1000, category: 'bags', silhouette: 'bag', badge: 'New' }),
    make('c', { priceCents: 2000, brand: 'Kova' }),
    make('d', {
      priceCents: 9000,
      category: 'perfume',
      silhouette: 'perfume',
      sizes: ['30 ml', '100 ml'],
      sizePriceCents: { '100 ml': 20000 },
    }),
  ];
  departments(): readonly Department[] {
    return [
      { slug: 'fashion', label: 'Fashion', tagline: '', silhouette: 'dress', tone: '#000', colorLabel: 'Colour', sizeLabel: 'Size', detailsLabel: '', returnsNote: '' },
      { slug: 'fragrance', label: 'Fragrance', tagline: '', silhouette: 'perfume', tone: '#000', colorLabel: 'Edition', sizeLabel: 'Volume', detailsLabel: '', returnsNote: '' },
    ];
  }
  categories(): readonly Category[] {
    return [
      { slug: 'dresses', department: 'fashion', label: 'Dresses', silhouette: 'dress', tone: '#000' },
      { slug: 'bags', department: 'fashion', label: 'Bags', silhouette: 'bag', tone: '#000' },
      { slug: 'perfume', department: 'fragrance', label: 'Perfume', silhouette: 'perfume', tone: '#000' },
    ];
  }
  all(): readonly Product[] {
    return this.items;
  }
  byId(id: string): Product | undefined {
    return this.items.find((p) => p.id === id);
  }
  load(): Promise<void> {
    return Promise.resolve();
  }
}

describe('CatalogService', () => {
  let service: CatalogService;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [{ provide: ProductRepository, useValue: new FakeProductRepository() }] });
    service = TestBed.inject(CatalogService);
  });

  it('filters by category', () => {
    expect(service.search({ category: 'bags' }).map((p) => p.id)).toEqual(['b']);
  });

  it('matches search terms across name and brand', () => {
    expect(service.search({ q: 'satin' }).map((p) => p.id)).toEqual(['a']);
    expect(service.search({ q: 'kova' }).map((p) => p.id)).toEqual(['c']);
  });

  it('filters by department', () => {
    expect(service.search({ department: 'fragrance' }).map((p) => p.id)).toEqual(['d']);
    expect(service.search({ department: 'fashion' }).length).toBe(3);
  });

  it('resolves a product department for its labels', () => {
    expect(service.departmentOf(service.product('d')!)?.sizeLabel).toBe('Volume');
  });

  it('applies sort strategies using the lowest size price', () => {
    expect(service.search({ sort: 'price-asc' }).map((p) => p.id)).toEqual(['b', 'c', 'a', 'd']);
    expect(service.search({ sort: 'price-desc' }).map((p) => p.id)).toEqual(['d', 'a', 'c', 'b']);
    expect(service.search({ sort: 'newest' })[0].id).toBe('b');
  });

  it('ranks related items by category, then department', () => {
    expect(service.related(service.product('a')!).map((p) => p.id)).toEqual(['c', 'b', 'd']);
  });
});
