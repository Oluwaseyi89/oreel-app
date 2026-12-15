import { DepartmentDto, PickDto, ProductDto } from '../api/api.models';
import { toCatalogTaxonomy, toPick, toProduct } from './catalog.mapper';

export const perfumeDto: ProductDto = {
  id: '0193b5a0-1111-7000-8000-000000000001',
  slug: 'oud-rose-parfum',
  name: 'Oud & rose eau de parfum',
  brand: 'Maison Noor',
  department: 'fragrance',
  category: 'perfume',
  silhouette: 'perfume',
  priceCents: 9500,
  compareAtCents: 12000,
  colors: [{ name: 'Original', hex: '#D9A441' }],
  sizes: ['30 ml', '50 ml', '100 ml'],
  variants: [
    { id: 'v30', sku: 'OUD-30', color: 'Original', size: '30 ml', priceCents: 9500, compareAtCents: 12000, inStock: true },
    { id: 'v50', sku: 'OUD-50', color: 'Original', size: '50 ml', priceCents: 14500, compareAtCents: null, inStock: true },
    { id: 'v100', sku: 'OUD-100', color: 'Original', size: '100 ml', priceCents: 21000, compareAtCents: null, inStock: false },
  ],
  badge: 'Sale',
  description: 'Rose over smoked oud.',
  details: ['Eau de parfum'],
  rating: 4.5,
  reviewCount: 2,
  isHazmat: true,
  inStock: true,
};

describe('catalog mapper', () => {
  it('maps a product to the view model keyed by slug', () => {
    const product = toProduct(perfumeDto);

    expect(product.id).toBe('oud-rose-parfum');
    expect(product.productId).toBe(perfumeDto.id);
    expect(product.priceCents).toBe(9500);
    expect(product.compareAtCents).toBe(12000);
    expect(product.badge).toBe('Sale');
    expect(product.isHazmat).toBe(true);
  });

  it('derives per-size prices from the variants', () => {
    expect(toProduct(perfumeDto).sizePriceCents).toEqual({ '50 ml': 14500, '100 ml': 21000 });
    expect(toProduct({ ...perfumeDto, variants: [perfumeDto.variants[0]], sizes: ['30 ml'] }).sizePriceCents).toBeUndefined();
  });

  it('keeps variants for adding the exact colour and size to the bag', () => {
    expect(toProduct(perfumeDto).variants.map((v) => [v.id, v.size, v.inStock])).toEqual([
      ['v30', '30 ml', true],
      ['v50', '50 ml', true],
      ['v100', '100 ml', false],
    ]);
  });

  it('drops unknown badges and null compare-at prices', () => {
    const product = toProduct({ ...perfumeDto, badge: 'Mystery', compareAtCents: null });

    expect(product.badge).toBeUndefined();
    expect(product.compareAtCents).toBeUndefined();
  });

  it('flattens departments into departments and categories', () => {
    const dto: DepartmentDto = {
      slug: 'fragrance',
      label: 'Fragrance',
      tagline: 'Eaux de parfum',
      silhouette: 'perfume',
      tone: '#D9A441',
      colorLabel: 'Edition',
      sizeLabel: 'Volume',
      detailsLabel: 'Notes & wear',
      returnsNote: 'Sealed bottles return within 30 days',
      returnWindowDays: 30,
      categories: [{ slug: 'perfume', label: 'Perfume', silhouette: 'perfume', tone: '#D9A441' }],
    };

    const { departments, categories } = toCatalogTaxonomy([dto]);

    expect(departments[0].sizeLabel).toBe('Volume');
    expect(categories).toEqual([{ slug: 'perfume', department: 'fragrance', label: 'Perfume', silhouette: 'perfume', tone: '#D9A441' }]);
  });

  it("maps picks, counting other shoppers' saves separately from mine", () => {
    const dto: PickDto = {
      id: 'p1',
      slug: 'date-night-glam',
      title: 'Date-night glam',
      curator: 'Zainab Bello',
      curatorHandle: 'zainab.glam',
      mood: 'Beauty',
      saves: 10,
      savedByMe: true,
      products: [{ productId: 'x', slug: 'oud-rose-parfum', name: 'Oud', brand: 'Noor', fromPriceCents: 9500, silhouette: 'perfume', tone: '#D9A441' }],
    };

    expect(toPick(dto)).toEqual({
      id: 'date-night-glam',
      title: 'Date-night glam',
      curator: 'Zainab Bello',
      curatorHandle: 'zainab.glam',
      mood: 'Beauty',
      productIds: ['oud-rose-parfum'],
      saves: 9,
      savedByMe: true,
    });
  });
});
