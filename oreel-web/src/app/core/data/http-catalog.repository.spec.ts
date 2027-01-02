import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { HttpPickRepository, HttpProductRepository } from './http-catalog.repository';
import { perfumeDto } from './catalog.mapper.spec';

const page = <T>(items: T[], pageNo: number, totalPages: number) => ({ items, page: pageNo, pageSize: 100, totalCount: items.length, totalPages });

describe('HttpProductRepository', () => {
  let repo: HttpProductRepository;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    repo = TestBed.inject(HttpProductRepository);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('loads departments and every page of products', async () => {
    const loaded = repo.load();

    backend.expectOne('/api/v1/catalog/departments').flush([
      { slug: 'fragrance', label: 'Fragrance', tagline: '', silhouette: 'perfume', tone: '#000', colorLabel: 'Edition', sizeLabel: 'Volume', detailsLabel: '', returnsNote: '', returnWindowDays: 30, categories: [{ slug: 'perfume', label: 'Perfume', silhouette: 'perfume', tone: '#000' }] },
    ]);
    backend.expectOne('/api/v1/catalog/products?page=1&pageSize=100').flush(page([perfumeDto], 1, 2));
    await Promise.resolve();
    backend.expectOne('/api/v1/catalog/products?page=2&pageSize=100').flush(page([{ ...perfumeDto, id: 'p2', slug: 'second' }], 2, 2));
    await loaded;

    expect(repo.all().map((p) => p.id)).toEqual(['oud-rose-parfum', 'second']);
    expect(repo.byId('second')?.productId).toBe('p2');
    expect(repo.departments().map((d) => d.slug)).toEqual(['fragrance']);
    expect(repo.categories().map((c) => c.slug)).toEqual(['perfume']);
  });
});

describe('HttpPickRepository', () => {
  it('loads picks', async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    const repo = TestBed.inject(HttpPickRepository);
    const backend = TestBed.inject(HttpTestingController);

    const loaded = repo.load();
    backend.expectOne('/api/v1/picks?page=1&pageSize=100').flush(
      page([{ id: 'p', slug: 'date-night-glam', title: 'Date night', curator: 'Z', curatorHandle: 'z', mood: 'Beauty', saves: 3, savedByMe: false, products: [] }], 1, 1),
    );
    await loaded;

    expect(repo.byId('date-night-glam')?.saves).toBe(3);
    backend.verify();
  });
});
