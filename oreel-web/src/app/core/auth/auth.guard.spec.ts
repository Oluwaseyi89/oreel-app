import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { AuthService } from './auth.service';
import { signedInGuard } from './auth.guard';

describe('signedInGuard', () => {
  const run = (signedIn: boolean) => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthService, useValue: { restore: () => Promise.resolve(signedIn ? {} : null) } }],
    });
    return TestBed.runInInjectionContext(() =>
      signedInGuard({} as ActivatedRouteSnapshot, { url: '/checkout' } as RouterStateSnapshot),
    ) as Promise<boolean | UrlTree>;
  };

  it('lets signed-in shoppers through', async () => {
    expect(await run(true)).toBe(true);
  });

  it('sends guests to sign in, then back', async () => {
    const result = await run(false);

    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/sign-in?returnUrl=%2Fcheckout');
  });
});
