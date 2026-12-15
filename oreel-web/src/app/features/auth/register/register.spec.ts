import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { Register } from './register';

describe('Register', () => {
  const setup = () => {
    const calls: unknown[][] = [];
    TestBed.configureTestingModule({
      imports: [Register],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { register: (...args: unknown[]) => (calls.push(args), Promise.resolve({ displayName: 'Ada Obi' })) } },
      ],
    });
    const navigated: string[] = [];
    TestBed.inject(Router).navigateByUrl = ((url: string) => (navigated.push(url), Promise.resolve(true))) as Router['navigateByUrl'];
    const fixture = TestBed.createComponent(Register);
    fixture.detectChanges();
    return { fixture, calls, navigated, el: fixture.nativeElement as HTMLElement };
  };

  const fill = (el: HTMLElement, name: string, value: string) => {
    const input = el.querySelector<HTMLInputElement>(`input[name="${name}"]`)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  };

  it('creates the account and lands on the profile', async () => {
    const { fixture, calls, navigated, el } = setup();

    fill(el, 'displayName', 'Ada Obi');
    fill(el, 'email', 'ada@oreel.test');
    fill(el, 'password', 's3cret-pass1');
    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(calls).toEqual([['Ada Obi', 'ada@oreel.test', 's3cret-pass1']]);
    expect(navigated).toEqual(['/profile']);
  });

  it('enforces the password policy before calling the API', async () => {
    const { fixture, calls, el } = setup();

    fill(el, 'displayName', 'Ada Obi');
    fill(el, 'email', 'ada@oreel.test');
    fill(el, 'password', 'lettersonly');
    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
    fixture.detectChanges();

    expect(calls).toEqual([]);
    expect(el.textContent).toContain('at least 8 characters, with a letter and a number');
  });
});
