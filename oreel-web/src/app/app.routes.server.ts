import { inject } from '@angular/core';
import { RenderMode, ServerRoute } from '@angular/ssr';
import { PickRepository, ProductRepository } from './core/data/repositories';

export const serverRoutes: ServerRoute[] = [
  {
    path: 'product/:id',
    renderMode: RenderMode.Prerender,
    getPrerenderParams: async () => inject(ProductRepository).all().map((p) => ({ id: p.id })),
  },
  {
    path: 'picks/:id',
    renderMode: RenderMode.Prerender,
    getPrerenderParams: async () => inject(PickRepository).all().map((p) => ({ id: p.id })),
  },
  {
    path: '**',
    renderMode: RenderMode.Prerender,
  },
];
