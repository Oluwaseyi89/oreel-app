import { Product } from './catalog.models';
import { compareAtCentsFor, fromPriceCents, hasVariablePrice, unitPriceCents } from './pricing';

const perfume = {
  priceCents: 9500,
  compareAtCents: 12000,
  sizes: ['30 ml', '50 ml', '100 ml'],
  sizePriceCents: { '50 ml': 14500, '100 ml': 21000 },
} as unknown as Product;

describe('pricing', () => {
  it('prices each size, falling back to the base price', () => {
    expect(unitPriceCents(perfume, '100 ml')).toBe(21000);
    expect(unitPriceCents(perfume, '30 ml')).toBe(9500);
    expect(unitPriceCents(perfume, null)).toBe(9500);
  });

  it('reports the lowest price and whether sizes vary', () => {
    expect(fromPriceCents(perfume)).toBe(9500);
    expect(hasVariablePrice(perfume)).toBe(true);
    expect(hasVariablePrice({ ...perfume, sizePriceCents: undefined })).toBe(false);
  });

  it('applies compare-at only to the base price', () => {
    expect(compareAtCentsFor(perfume, '30 ml')).toBe(12000);
    expect(compareAtCentsFor(perfume, '100 ml')).toBeUndefined();
  });
});
