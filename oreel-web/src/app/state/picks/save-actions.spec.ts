import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { ToastService } from '../../core/services/toast.service';
import { SaveActions } from './save-actions';
import { SavedStore } from './saved.store';

describe('SaveActions', () => {
  const setup = (outcome: Promise<string>) => {
    const toasts: string[] = [];
    const navigations: unknown[][] = [];
    TestBed.configureTestingModule({
      providers: [
        { provide: SavedStore, useValue: { toggleProduct: () => outcome, togglePick: () => outcome } },
        { provide: ToastService, useValue: { show: (m: string) => toasts.push(m) } },
        { provide: Router, useValue: { url: '/product/x', navigate: (...args: unknown[]) => navigations.push(args) } },
      ],
    });
    return { actions: TestBed.inject(SaveActions), toasts, navigations };
  };

  it('confirms a save', async () => {
    const { actions, toasts } = setup(Promise.resolve('saved'));

    await actions.toggleProduct('x');

    expect(toasts).toEqual(['Saved to your wishlist']);
  });

  it('sends guests to sign in and back', async () => {
    const { actions, toasts, navigations } = setup(Promise.resolve('sign-in-required'));

    await actions.togglePick('date-night');

    expect(toasts).toEqual(['Sign in to save your favourites']);
    expect(navigations).toEqual([[['/sign-in'], { queryParams: { returnUrl: '/product/x' } }]]);
  });

  it('explains failures', async () => {
    const { actions, toasts } = setup(Promise.reject(new Error('boom')));

    await actions.toggleProduct('x');

    expect(toasts).toEqual(['Something went wrong. Please try again.']);
  });
});
