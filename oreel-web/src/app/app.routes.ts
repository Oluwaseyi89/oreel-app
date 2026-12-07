import { Routes } from '@angular/router';
import { MobileShell } from './design-system/layouts/mobile-shell/mobile-shell';

/** Feature screens are lazy-loaded so the first mobile paint ships only the shell + home. */
export const routes: Routes = [
  {
    path: '',
    component: MobileShell,
    children: [
      { path: '', title: 'Oreel — Premium fashion, picked for you', loadComponent: () => import('./features/home/home').then((m) => m.Home) },
      { path: 'shop', title: 'Shop · Oreel', loadComponent: () => import('./features/catalog/product-list/product-list').then((m) => m.ProductList) },
      {
        path: 'product/:id',
        title: 'Product · Oreel',
        data: { immersive: true },
        loadComponent: () => import('./features/catalog/product-detail/product-detail').then((m) => m.ProductDetail),
      },
      { path: 'discover', title: 'Discover picks · Oreel', loadComponent: () => import('./features/picks/pick-feed/pick-feed').then((m) => m.PickFeed) },
      { path: 'picks/:id', title: 'Pick · Oreel', loadComponent: () => import('./features/picks/pick-detail/pick-detail').then((m) => m.PickDetail) },
      { path: 'cart', title: 'Your bag · Oreel', loadComponent: () => import('./features/cart/cart').then((m) => m.Cart) },
      { path: 'orders', title: 'Orders · Oreel', loadComponent: () => import('./features/orders/order-history/order-history').then((m) => m.OrderHistory) },
      { path: 'wishlist', title: 'Wishlist · Oreel', loadComponent: () => import('./features/wishlist/wishlist').then((m) => m.Wishlist) },
      { path: 'profile', title: 'Profile · Oreel', loadComponent: () => import('./features/profile/account-settings/account-settings').then((m) => m.AccountSettings) },
      { path: '**', redirectTo: '' },
    ],
  },
];
