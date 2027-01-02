import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AuthService, UserProfile } from '../../core/auth/auth.service';
import { PickRepository } from '../../core/data/repositories';
import { Pick } from '../../core/models/catalog.models';
import { SavedStore } from './saved.store';

const ada: UserProfile = { id: 'u1', email: 'ada@oreel.test', displayName: 'Ada', handle: 'ada', preferredCurrency: 'USD', roles: [] };
const pick = (id: string, savedByMe: boolean): Pick => ({ id, title: id, curator: 'Z', curatorHandle: 'z', mood: 'Beauty', productIds: [], saves: 0, savedByMe });

describe('SavedStore', () => {
  const user = signal<UserProfile | null>(null);
  const picks = signal<Pick[]>([]);
  let backend: HttpTestingController;
  const settle = () => new Promise((resolve) => setTimeout(resolve));

  const start = () => {
    const store = TestBed.inject(SavedStore);
    TestBed.tick();
    return store;
  };

  beforeEach(() => {
    user.set(null);
    picks.set([]);
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { user, isSignedIn: () => user() !== null } },
        {
          provide: PickRepository,
          useValue: { all: () => picks(), load: () => (picks.set([pick('date-night', true), pick('workwear', false)]), Promise.resolve()) },
        },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('asks guests to sign in before saving anything', async () => {
    const store = start();

    expect(await store.toggleProduct('satin-slip-dress')).toBe('sign-in-required');
    expect(await store.togglePick('date-night')).toBe('sign-in-required');
    expect(store.productCount()).toBe(0);
  });

  it("loads the shopper's wishlist and saved picks on sign-in", async () => {
    const store = start();

    user.set(ada);
    TestBed.tick();
    backend.expectOne('/api/v1/me/wishlist').flush([{ productId: 'x', slug: 'satin-slip-dress', name: '', brand: '', fromPriceCents: 0, silhouette: 'dress', tone: '#000' }]);
    await settle();

    expect(store.productIds()).toEqual(['satin-slip-dress']);
    expect(store.pickIds()).toEqual(['date-night']);
  });

  it('saves and unsaves products on the server', async () => {
    user.set(ada);
    const store = start();
    backend.expectOne('/api/v1/me/wishlist').flush([]);
    await settle();

    const saved = store.toggleProduct('oud-rose-parfum');
    expect(store.isProductSaved('oud-rose-parfum')).toBe(true);
    backend.expectOne({ method: 'PUT', url: '/api/v1/me/wishlist/oud-rose-parfum' }).flush(null);
    expect(await saved).toBe('saved');

    const removed = store.toggleProduct('oud-rose-parfum');
    backend.expectOne({ method: 'DELETE', url: '/api/v1/me/wishlist/oud-rose-parfum' }).flush(null);
    expect(await removed).toBe('removed');
    expect(store.productCount()).toBe(0);
  });

  it('rolls back an optimistic save the server rejects', async () => {
    user.set(ada);
    const store = start();
    backend.expectOne('/api/v1/me/wishlist').flush([]);
    await settle();

    const saving = store.togglePick('workwear');
    backend.expectOne({ method: 'PUT', url: '/api/v1/picks/workwear/save' }).flush(null, { status: 500, statusText: 'Error' });

    await expect(saving).rejects.toBeTruthy();
    expect(store.isPickSaved('workwear')).toBe(false);
  });

  it('forgets saved items on sign-out', async () => {
    user.set(ada);
    const store = start();
    backend.expectOne('/api/v1/me/wishlist').flush([{ productId: 'x', slug: 'a', name: '', brand: '', fromPriceCents: 0, silhouette: 'dress', tone: '#000' }]);
    await settle();

    user.set(null);
    TestBed.tick();

    expect(store.productIds()).toEqual([]);
    expect(store.pickIds()).toEqual([]);
  });
});
