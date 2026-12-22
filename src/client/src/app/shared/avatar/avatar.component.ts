import { ChangeDetectionStrategy, Component, Input } from '@angular/core';

// Calm colors that keep white initials readable.
const COLORS = ['#0f766e', '#1d4ed8', '#7c3aed', '#be185d', '#b45309', '#15803d', '#0369a1'];

/** A round avatar with the user's initials, colored by their name. */
@Component({
  selector: 'app-avatar',
  template: `<span
    class="avatar"
    [style.background-color]="color"
    [style.width.px]="size"
    [style.height.px]="size"
    [style.font-size.px]="size * 0.4"
    [attr.title]="name"
    >{{ initials }}</span
  >`,
  styles: `
    .avatar {
      display: inline-flex;
      flex-shrink: 0;
      align-items: center;
      justify-content: center;
      border-radius: 50%;
      color: #fff;
      font-weight: 600;
      letter-spacing: 0.02em;
      user-select: none;
    }
  `,
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false,
})
export class AvatarComponent {
  @Input() name: string | undefined = '';
  @Input() size = 36;

  get initials(): string {
    const parts = (this.name ?? '').trim().split(/\s+/).filter(Boolean);
    const letters = parts.length > 1 ? parts[0][0] + parts[parts.length - 1][0] : (parts[0] ?? '?').slice(0, 2);
    return letters.toUpperCase();
  }

  get color(): string {
    let hash = 0;
    for (const char of this.name ?? '') {
      hash = (hash * 31 + char.charCodeAt(0)) | 0;
    }
    return COLORS[Math.abs(hash) % COLORS.length];
  }
}
