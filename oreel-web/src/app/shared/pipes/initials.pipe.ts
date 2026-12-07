import { Pipe, PipeTransform } from '@angular/core';

/** "Amara Okafor" → "AO". */
@Pipe({ name: 'initials' })
export class InitialsPipe implements PipeTransform {
  transform(name: string | null | undefined, max = 2): string {
    return (name ?? '')
      .split(/\s+/)
      .filter(Boolean)
      .map((w) => w[0].toUpperCase())
      .join('')
      .slice(0, max);
  }
}
